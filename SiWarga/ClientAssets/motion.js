// Small, one-shot page entrances. Content is visible by default, even without GSAP.
(() => {
  const engine = window.gsap;
  if (!engine || window.__siwargaMotionReady) return;
  window.__siwargaMotionReady = true;

  const start = () => {
    const media = engine.matchMedia();
    media.add("(prefers-reduced-motion: no-preference)", () => {
      if (document.hidden) return;
      const selectors = [
        ".welcome-hero__content",
        ".public-card",
        ".auth-form__heading",
        ".auth-panel > h1",
        ".resident-main > h1",
        ".resident-main > header",
        ".admin-dashboard-intro",
        ".account-settings > header",
        ".admin-dashboard-metric",
        ".resident-summary-card"
      ];
      const maxTargets = window.innerWidth < 768 ? 4 : 8;
      const targets = [...new Set(document.querySelectorAll(selectors.join(",")))]
        .filter(element => {
          if (!(element instanceof HTMLElement) || element.contains(document.activeElement)) return false;
          const rect = element.getBoundingClientRect();
          return rect.width > 0 && rect.height > 0 && rect.top < window.innerHeight && rect.bottom > 0;
        })
        .slice(0, maxTargets);
      if (!targets.length) return;

      const entrance = engine.fromTo(targets, { y: 8, opacity: 0.88 }, {
        y: 0, opacity: 1, duration: 0.32, stagger: 0.035,
        ease: "power1.out", clearProps: "transform,opacity", overwrite: "auto"
      });
      // Interacting with the page completes movement immediately; fields/buttons stay stable.
      const finish = () => entrance.progress(1);
      const onVisibility = () => { if (document.hidden) finish(); };
      document.addEventListener("pointerdown", finish, { once: true, capture: true });
      document.addEventListener("keydown", finish, { once: true, capture: true });
      document.addEventListener("focusin", finish, { once: true });
      document.addEventListener("visibilitychange", onVisibility);
      return () => {
        document.removeEventListener("pointerdown", finish, true);
        document.removeEventListener("keydown", finish, true);
        document.removeEventListener("focusin", finish);
        document.removeEventListener("visibilitychange", onVisibility);
      };
    });
    // Reverting restores original styles, including when leaving via the back/forward cache.
    window.addEventListener("pagehide", () => media.revert(), { once: true });
  };

  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", start, { once: true });
  else start();
})();
