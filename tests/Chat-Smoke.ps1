# Runs only in the random LocalDB fixture owned and cleaned up by Appointment-Smoke.ps1.
function Chat-Post($path,$page,$session,[hashtable]$fields) {
    $fields['__RequestVerificationToken']=Experience-Token $page
    return Invoke-WebRequest "$baseUrl/Chat/$path" -Method Post -WebSession $session -Body $fields -Headers @{Accept='application/json'} -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
}
$chatPage=Invoke-WebRequest "$baseUrl/Warga/SapaPakRt" -WebSession $residentSession
$otherChatPage=Invoke-WebRequest "$baseUrl/Warga/SapaPakRt" -WebSession $otherSession
Check ($chatPage.StatusCode -eq 200 -and $chatPage.Content -match 'Pesan untuk Ketua RT') 'Separate resident chat page missing.'
Check ((Experience-Sql 'SELECT COUNT(*) FROM chat_conversations') -eq '0') 'A GET request created a conversation.'
$appointmentCount=Experience-Sql 'SELECT COUNT(*) FROM janji_temu'
$chatKey=[Guid]::NewGuid().ToString()
$sent=Chat-Post 'Send' $chatPage $residentSession @{Body='<script>CHAT_LITERAL</script>';ClientMessageId=$chatKey;SenderUserId=1;Role='Admin RT'}
Check ($sent.StatusCode -eq 200) ("Resident chat send failed: "+$sent.Content)
$conversationId=($sent.Content|ConvertFrom-Json).conversationId
$ownerId=Experience-Sql "SELECT id_user FROM users WHERE username='warga_pengumuman_uji'"
Check ((Experience-Sql "SELECT SenderUserId FROM chat_messages WHERE ConversationId=$conversationId") -eq $ownerId) 'Posted sender spoofed the message owner.'
$repeat=Chat-Post 'Send' $chatPage $residentSession @{Body='<script>CHAT_LITERAL</script>';ClientMessageId=$chatKey;ConversationId=$conversationId}
Check ($repeat.StatusCode -eq 200 -and (Experience-Sql 'SELECT COUNT(*) FROM chat_messages') -eq '1') 'Retry duplicated a message.'
$keyReuse=Chat-Post 'Send' $chatPage $residentSession @{Body='different';ClientMessageId=$chatKey;ConversationId=$conversationId}
Check ($keyReuse.StatusCode -eq 409) 'Idempotency key allowed different content.'
$firstFeed=Invoke-RestMethod "$baseUrl/Chat/Feed" -WebSession $residentSession
Check ($firstFeed.messages.Count -eq 1 -and $firstFeed.messages[0].mine -and $firstFeed.messages[0].sender -eq 'Warga') 'Resident sender identity incorrect.'
$firstMessage=$firstFeed.messages[0].id
$safePage=Invoke-WebRequest "$baseUrl/Warga/SapaPakRt" -WebSession $residentSession
Check ($safePage.Content -match '&lt;script&gt;CHAT_LITERAL&lt;/script&gt;' -and $safePage.Content -notmatch '<script>CHAT_LITERAL') 'Chat HTML is not encoded.'
$adminChatPage=Invoke-WebRequest "$baseUrl/Pengurus/SapaPakRt/$conversationId" -WebSession $adminSession
Check ($adminChatPage.Content -match 'CHAT_LITERAL') 'Chairman cannot read resident message.'
$noticeId=Experience-Sql "SELECT NotificationId FROM chat_messages WHERE Id=$firstMessage"
Check (@((Experience-Feed $adminSession).items|Where-Object {$_.id -eq $noticeId}).Count -eq 1) 'Chairman did not receive chat notification.'
foreach($staffName in @('cash_staff','secretary_staff','technical_staff')) {
    $session=$staffSessions[$staffName]
    foreach($path in @("Pengurus/SapaPakRt/$conversationId","Chat/Feed?conversationId=$conversationId",'Chat/Threads')) {
        $blocked=Invoke-WebRequest "$baseUrl/$path" -WebSession $session -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
        Check ($blocked.StatusCode -eq 302 -and $blocked.Headers.Location -match 'AksesDitolak') "$staffName reached private chat $path."
    }
    $staffPage=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $session
    $blocked=Chat-Post 'Send' $staffPage $session @{ConversationId=$conversationId;Body='not chairman';ClientMessageId=[Guid]::NewGuid().ToString()}
    Check ($blocked.StatusCode -eq 302 -and $blocked.Headers.Location -match 'AksesDitolak') "$staffName could reply to chat."
    Check (@((Experience-Feed $session).items|Where-Object {$_.id -eq $noticeId}).Count -eq 0) "$staffName received a private chat notification."
}
$secretaryAppointments=Invoke-WebRequest "$baseUrl/Pengurus/JanjiTemu" -WebSession $secretarySession
Check ($secretaryAppointments.StatusCode -eq 200) 'Secretary lost existing appointment permission.'
foreach($path in @("Chat/Feed?conversationId=$conversationId",'Chat/Threads')) {
    $blocked=Invoke-WebRequest "$baseUrl/$path" -WebSession $otherSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($blocked.StatusCode -in @(404,302)) 'Another resident read a private conversation.'
}
$blocked=Chat-Post 'Send' $otherChatPage $otherSession @{ConversationId=$conversationId;Body='intrusion';ClientMessageId=[Guid]::NewGuid().ToString()}
Check ($blocked.StatusCode -eq 404) 'Another resident posted to a private conversation.'
$blocked=Chat-Post 'Read' $otherChatPage $otherSession @{conversationId=$conversationId;lastMessageId=$firstMessage}
Check ($blocked.StatusCode -eq 404) 'Another resident marked private chat read.'
$anonymous=Invoke-WebRequest "$baseUrl/Chat/Feed?conversationId=$conversationId" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
Check ($anonymous.StatusCode -eq 302 -and $anonymous.Headers.Location -match 'Login') 'Chat is accessible anonymously.'
$noCsrf=Invoke-WebRequest "$baseUrl/Chat/Send" -WebSession $residentSession -Method Post -Body @{Body='no token';ClientMessageId=[Guid]::NewGuid().ToString()} -SkipHttpErrorCheck
Check ($noCsrf.StatusCode -eq 400) 'Chat send is missing CSRF protection.'
$noCsrfRead=Invoke-WebRequest "$baseUrl/Chat/Read" -WebSession $adminSession -Method Post -Body @{conversationId=$conversationId;lastMessageId=$firstMessage} -SkipHttpErrorCheck
Check ($noCsrfRead.StatusCode -eq 400) 'Chat read is missing CSRF protection.'
foreach($body in @('   ',('x'*2001))) {
    $invalid=Chat-Post 'Send' $chatPage $residentSession @{Body=$body;ClientMessageId=[Guid]::NewGuid().ToString()}
    Check ($invalid.StatusCode -eq 400) 'Invalid chat text accepted.'
}
$invalid=Chat-Post 'Send' $chatPage $residentSession @{Body='missing retry key'}
Check ($invalid.StatusCode -eq 400) 'Empty retry key accepted.'
Write-Output 'PASS: Separate private chat, server sender identity, idempotency, safe text, Chairman-only GET/POST/notifications, resident isolation, validation and CSRF.'

$read=Chat-Post 'Read' $adminChatPage $adminSession @{conversationId=$conversationId;lastMessageId=$firstMessage}
Check ($read.StatusCode -eq 204) ("Chairman read failed: "+$read.Content)
$reply=Chat-Post 'Send' $adminChatPage $adminSession @{ConversationId=$conversationId;Body='BALASAN_KETUA_RT';ClientMessageId=[Guid]::NewGuid().ToString()}
Check ($reply.StatusCode -eq 200) ("Chairman reply failed: "+$reply.Content)
$replyId=Experience-Sql "SELECT MAX(Id) FROM chat_messages WHERE ConversationId=$conversationId"
$replyNotice=Experience-Sql "SELECT NotificationId FROM chat_messages WHERE Id=$replyId"
Check (@((Experience-Feed $residentSession).items|Where-Object {$_.id -eq $replyNotice -and -not $_.read}).Count -eq 1) 'Resident reply notification missing.'
Check (@((Experience-Feed $otherSession).items|Where-Object {$_.id -eq $replyNotice}).Count -eq 0) 'Reply notification leaked to another resident.'
$late=Chat-Post 'Send' $chatPage $residentSession @{Body='LATE_ARRIVAL';ClientMessageId=[Guid]::NewGuid().ToString()}
Check ($late.StatusCode -eq 200) 'Later message failed.'
$lateId=Experience-Sql "SELECT MAX(Id) FROM chat_messages WHERE ConversationId=$conversationId"
$lateNotice=Experience-Sql "SELECT NotificationId FROM chat_messages WHERE Id=$lateId"
$null=Chat-Post 'Read' $adminChatPage $adminSession @{conversationId=$conversationId;lastMessageId=$firstMessage}
Check (@((Experience-Feed $adminSession).items|Where-Object {$_.id -eq $lateNotice -and -not $_.read}).Count -eq 1) 'Reading an old snapshot hid a later message.'
$null=Chat-Post 'Read' $chatPage $residentSession @{conversationId=$conversationId;lastMessageId=$replyId}
Check ((Experience-Sql "SELECT COUNT(*) FROM notification_reads WHERE id_notification=$replyNotice AND id_user=$ownerId") -eq '1') 'Resident read status not persisted.'
$null=Chat-Post 'Read' $chatPage $residentSession @{conversationId=$conversationId;lastMessageId=$firstMessage}
Check ((Experience-Sql "SELECT LastMessageId FROM chat_reads WHERE ConversationId=$conversationId AND UserId=$ownerId") -eq $replyId) 'An older snapshot moved the read cursor backwards.'
Check ((Experience-Sql 'SELECT COUNT(*) FROM janji_temu') -eq $appointmentCount) 'Chat created or changed appointment records.'
$appointmentPage=Invoke-WebRequest "$baseUrl/Warga/JanjiTemu" -WebSession $residentSession
Check ($appointmentPage.Content -match '<h1[^>]*>Janji Temu</h1>' -and $appointmentPage.Content -notmatch 'CHAT_LITERAL|BALASAN_KETUA_RT|Sapa Pak RT &amp; Janji') 'Appointments still mix chat into scheduling.'
Write-Output 'PASS: Two-way reply, private recipient notification, independent monotonic read state, late-message race and appointment separation.'

# More than one page of messages, inserted solely into this disposable fixture.
$null=Experience-Sql "DECLARE @n int=0; WHILE @n<65 BEGIN INSERT app_notifications(audience,module,id_warga,title,message,url,created_at) VALUES ('resident','chat',$residentId,N'Balasan uji',N'Pesan uji','/Warga/SapaPakRt',SYSUTCDATETIME()); DECLARE @notice bigint=SCOPE_IDENTITY(); INSERT chat_messages(ConversationId,SenderUserId,ClientMessageId,Body,SentAt,NotificationId) SELECT $conversationId,id_user,NEWID(),CONCAT(N'PAGINATION_',@n,REPLICATE(N'x',1900)),SYSUTCDATETIME(),@notice FROM users WHERE username='admin_pengumuman_uji'; SET @n=@n+1; END;"
$recent=Invoke-RestMethod "$baseUrl/Chat/Feed" -WebSession $residentSession
Check ($recent.messages.Count -eq 50 -and $recent.hasOlder) 'Newest chat page is not bounded.'
$before=$recent.messages[0].id
$previous=Invoke-RestMethod "$baseUrl/Chat/Feed?before=$before" -WebSession $residentSession
Check ($previous.messages.Count -gt 0 -and ($previous.messages|Where-Object {$_.id -ge $before}).Count -eq 0) 'Older cursor leaked or duplicated messages.'
$after=Invoke-RestMethod "$baseUrl/Chat/Feed?after=$firstMessage" -WebSession $residentSession
Check ($after.messages.Count -eq 50 -and $after.messages[0].id -eq $replyId) 'Forward cursor skipped messages.'
& node (Join-Path $PSScriptRoot 'chat-browser-smoke.cjs')
Check ($LASTEXITCODE -eq 0) 'Two-way chat browser workflow failed.'

# Two concurrent first sends for the same resident must share one conversation.
$chatCookie=$otherSession.Cookies.GetCookieHeader([Uri]$baseUrl)
$chatToken=Experience-Token $otherChatPage
$concurrent=1..2 | ForEach-Object -Parallel {
    $response=Invoke-WebRequest "$using:baseUrl/Chat/Send" -Method Post -Headers @{Cookie=$using:chatCookie;Accept='application/json'} -Body @{
        __RequestVerificationToken=$using:chatToken;Body="CONCURRENT_FIRST_$_";ClientMessageId=[Guid]::NewGuid().ToString()
    } -SkipHttpErrorCheck
    [pscustomobject]@{Status=$response.StatusCode;Body=$response.Content}
} -ThrottleLimit 2
Check (@($concurrent|Where-Object {$_.Status -ne 200}).Count -eq 0) ("Concurrent first send failed: "+($concurrent|ConvertTo-Json -Compress))
$otherOwner=Experience-Sql "SELECT id_user FROM users WHERE username='warga_kedua_uji'"
Check ((Experience-Sql "SELECT COUNT(*) FROM chat_conversations WHERE OwnerUserId=$otherOwner") -eq '1') 'Concurrent first sends created duplicate conversations.'
Check ((Experience-Sql "SELECT COUNT(*) FROM chat_messages m JOIN chat_conversations c ON c.Id=m.ConversationId WHERE c.OwnerUserId=$otherOwner") -eq '2') 'Concurrent first sends lost a message.'
$parallelRetryKey=[Guid]::NewGuid().ToString()
$concurrent=1..2 | ForEach-Object -Parallel {
    $response=Invoke-WebRequest "$using:baseUrl/Chat/Send" -Method Post -Headers @{Cookie=$using:chatCookie;Accept='application/json'} -Body @{
        __RequestVerificationToken=$using:chatToken;Body='CONCURRENT_RETRY';ClientMessageId=$using:parallelRetryKey
    } -SkipHttpErrorCheck
    [pscustomobject]@{Status=$response.StatusCode;Body=$response.Content}
} -ThrottleLimit 2
Check (@($concurrent|Where-Object {$_.Status -ne 200}).Count -eq 0) 'Concurrent identical retry failed.'
Check ((Experience-Sql "SELECT COUNT(*) FROM chat_messages WHERE ClientMessageId='$parallelRetryKey'") -eq '1') 'Concurrent retry duplicated a message.'
Write-Output 'PASS: Concurrent first sends share one thread; concurrent identical retries store one message and notification.'

# A changed role must revoke the existing cookie before another chat request.
$null=Experience-Sql "UPDATE users SET id_role=6 WHERE username='admin_pengumuman_uji';"
$revoked=Invoke-WebRequest "$baseUrl/Chat/Feed?conversationId=$conversationId" -WebSession $adminSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
Check ($revoked.StatusCode -eq 302 -and $revoked.Headers.Location -match 'AksesDitolak') 'A stale Chairman cookie kept chat access.'
$null=Experience-Sql "UPDATE users SET id_role=2 WHERE username='admin_pengumuman_uji';"
$null=Invoke-WebRequest "$baseUrl/Pengurus/Dashboard" -WebSession $adminSession
for($n=0;$n -lt 22;$n++) {
    $limited=Chat-Post 'Send' $otherChatPage $otherSession @{Body="limit test $n";ClientMessageId=[Guid]::NewGuid().ToString()}
    if($limited.StatusCode -eq 429){break}
    Check ($limited.StatusCode -eq 200) ("Unexpected chat throttle result: "+$limited.Content)
}
Check ($limited.StatusCode -eq 429 -and $limited.Headers['Retry-After']) 'Per-account send limit not enforced.'
$disabledOwner=Experience-Sql "SELECT id_warga FROM users WHERE username='warga_kedua_uji'"
$null=Experience-Sql "UPDATE warga SET status_warga='inactive' WHERE id_warga=$disabledOwner;"
$revoked=Invoke-WebRequest "$baseUrl/Chat/Feed" -WebSession $otherSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
Check ($revoked.StatusCode -eq 302 -and $revoked.Headers.Location -match 'Login') 'An inactive resident kept chat access.'
$null=Experience-Sql "UPDATE warga SET status_warga='active' WHERE id_warga=$disabledOwner;"
Write-Output 'PASS: Bounded cursor pagination, browser chat workflows, live role revocation, inactive-account revocation and per-account send limiting.'
