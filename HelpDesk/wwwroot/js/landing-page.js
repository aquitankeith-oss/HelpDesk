document.addEventListener("DOMContentLoaded", function () {
    var nav = document.querySelector(".landing-navbar");
    if (!nav) return;

    var links = Array.prototype.slice.call(nav.querySelectorAll(".landing-nav-link[href^='#']"));
    var sections = [];
    for (var i = 0; i < links.length; i++) {
        var href = links[i].getAttribute("href") || "";
        if (href.charAt(0) === "#" && href.length > 1) {
            var sec = document.getElementById(href.slice(1));
            if (sec) sections.push(sec);
        }
    }

    var menu = document.getElementById("landingNavigation");

    function activate(id) {
        for (var j = 0; j < links.length; j++) {
            var link = links[j];
            var href = link.getAttribute("href") || "";
            var active = href === "#" + id;
            link.classList.toggle("active", active);
            if (active) link.setAttribute("aria-current", "location");
            else link.removeAttribute("aria-current");
        }
    }

    var queued = false;
    function update() {
        queued = false;
        if (sections.length === 0) return;

        var line = nav.getBoundingClientRect().bottom + 24;
        var current = sections[0];
        for (var k = 0; k < sections.length; k++) {
            if (sections[k].getBoundingClientRect().top <= line) current = sections[k];
        }
        if (window.scrollY > 0 && window.scrollY + window.innerHeight >= document.documentElement.scrollHeight - 3) {
            current = sections[sections.length - 1];
        }
        if (current) activate(current.id);
    }

    function schedule() {
        if (!queued) {
            queued = true;
            requestAnimationFrame(update);
        }
    }

    for (var m = 0; m < links.length; m++) {
        (function (link) {
            link.addEventListener("click", function () {
                var href = link.getAttribute("href") || "";
                if (href.charAt(0) !== "#" || href.length <= 1) return;
                var targetId = href.slice(1);

                activate(targetId);
                var bs = window["bootstrap"];
                if (menu && menu.classList.contains("show") && bs && bs.Collapse) {
                    bs.Collapse.getOrCreateInstance(menu).hide();
                    menu.addEventListener("hidden.bs.collapse", function () {
                        var target = document.getElementById(targetId);
                        if (target) target.scrollIntoView({ block: "start" });
                        schedule();
                    }, { once: true });
                }
            });
        })(links[m]);
    }

    window.addEventListener("scroll", schedule, { passive: true });
    window.addEventListener("resize", schedule);
    window.addEventListener("hashchange", schedule);
    schedule();
});

// Reveal each below-the-fold section once; content remains visible without JS.
document.addEventListener("DOMContentLoaded", function () {
    if (!("IntersectionObserver" in window) ||
        window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) return;
            entry.target.classList.add("hd-scroll-reveal");
            observer.unobserve(entry.target);
        });
    }, { threshold: 0.05 });
    document.querySelectorAll(".landing-page .landing-section, .landing-page .landing-cta").forEach(function (section) {
        if (section.getBoundingClientRect().top >= window.innerHeight) observer.observe(section);
    });
});
