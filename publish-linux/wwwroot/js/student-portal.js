(function () {
    const navLinks = document.querySelectorAll("[data-student-nav]");
    navLinks.forEach((link) => {
        link.addEventListener("click", () => {
            navLinks.forEach((l) => l.classList.remove("active"));
            link.classList.add("active");
            const target = document.querySelector(link.getAttribute("href"));
            if (target) {
                target.scrollIntoView({ behavior: "smooth", block: "start" });
            }
            const sidebar = document.getElementById("studentSidebar");
            if (sidebar && window.bootstrap?.Offcanvas) {
                const instance = bootstrap.Offcanvas.getInstance(sidebar);
                instance?.hide();
            }
        });
    });

    // Week accordion: click week → show days only
    document.querySelectorAll("[data-week-toggle]").forEach((btn) => {
        btn.addEventListener("click", () => {
            const week = btn.closest(".tree-week");
            if (!week) return;

            const wasOpen = week.classList.contains("is-open");
            document.querySelectorAll(".tree-week.is-open").forEach((w) => {
                w.classList.remove("is-open");
                w.querySelector("[data-week-toggle]")?.setAttribute("aria-expanded", "false");
            });

            if (!wasOpen) {
                week.classList.add("is-open");
                btn.setAttribute("aria-expanded", "true");
            }
        });
    });

    // Day accordion: click day → show video + task for that day
    document.querySelectorAll("[data-day-toggle]").forEach((btn) => {
        btn.addEventListener("click", (e) => {
            e.stopPropagation();
            const day = btn.closest(".tree-day");
            const week = btn.closest(".tree-week");
            if (!day || !week) return;

            const wasOpen = day.classList.contains("is-open");
            week.querySelectorAll(".tree-day.is-open").forEach((d) => {
                d.classList.remove("is-open");
                d.querySelector("[data-day-toggle]")?.setAttribute("aria-expanded", "false");
            });

            if (!wasOpen) {
                day.classList.add("is-open");
                btn.setAttribute("aria-expanded", "true");
            }
        });
    });

    // After upload redirect: open week + day from hash (#day-guid)
    const hash = window.location.hash;
    if (hash && hash.startsWith("#day-")) {
        const dayEl = document.querySelector(hash);
        if (dayEl) {
            const week = dayEl.closest(".tree-week");
            if (week) {
                week.classList.add("is-open");
                week.querySelector("[data-week-toggle]")?.setAttribute("aria-expanded", "true");
            }
            dayEl.classList.add("is-open");
            dayEl.querySelector("[data-day-toggle]")?.setAttribute("aria-expanded", "true");
            setTimeout(() => dayEl.scrollIntoView({ behavior: "smooth", block: "start" }), 200);
        }
    }
})();
