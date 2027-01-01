using SiWarga.Data;

namespace SiWarga.Models;

public sealed record PublicHomeViewModel(IReadOnlyList<AnnouncementPreview> Announcements, IReadOnlyList<GalleryPhoto> Photos, bool Available = true);
