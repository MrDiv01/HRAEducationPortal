(function () {
    const navLinks = document.querySelectorAll("[data-portal-nav], [data-student-nav]");
    navLinks.forEach((link) => {
        link.addEventListener("click", (e) => {
            const href = link.getAttribute("href");
            if (!href || !href.startsWith("#")) {
                return;
            }

            e.preventDefault();
            navLinks.forEach((l) => l.classList.remove("active"));
            link.classList.add("active");
            const target = document.querySelector(href);
            if (target) {
                target.scrollIntoView({ behavior: "smooth", block: "start" });
            }
            const sidebar = document.getElementById("portalSidebar") || document.getElementById("studentSidebar");
            if (sidebar && window.bootstrap?.Offcanvas) {
                bootstrap.Offcanvas.getInstance(sidebar)?.hide();
            }
        });
    });

    document.querySelectorAll(".student-nav a.student-nav-link").forEach((link) => {
        link.addEventListener("click", () => {
            const sidebar = document.getElementById("portalSidebar");
            if (sidebar && window.bootstrap?.Offcanvas) {
                bootstrap.Offcanvas.getInstance(sidebar)?.hide();
            }
        });
    });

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

    document.querySelectorAll("[data-task-deadline-root]").forEach((root) => {
        const atWrap = root.querySelector("[data-deadline-at-wrap]");
        const atInput = root.querySelector("[data-deadline-at-input]");
        const sync = () => {
            const withDeadline = root.querySelector('[data-deadline-mode="deadline"]')?.checked === true;
            if (atWrap) {
                atWrap.classList.toggle("d-none", !withDeadline);
            }
            if (atInput) {
                atInput.required = withDeadline;
                if (!withDeadline) {
                    atInput.value = "";
                }
            }
        };
        root.querySelectorAll('input[name="HasDeadline"]').forEach((radio) => {
            radio.addEventListener("change", sync);
        });
        sync();
    });
})();
