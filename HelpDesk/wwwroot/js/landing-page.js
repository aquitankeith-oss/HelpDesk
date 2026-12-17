document.addEventListener("DOMContentLoaded", function () {
    var nav = document.querySelector(".landing-navbar");
    var navContainer = document.getElementById("landingNavigation");
    var pill = nav ? nav.querySelector(".landing-nav-pill") : null;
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

    var currentActiveId = "";
    var isProgrammaticScroll = false;
    var scrollLockTimer = null;

    function movePillTo(activeLink) {
        if (!pill || !navContainer || !activeLink || window.innerWidth <= 1040) {
            if (pill) pill.style.opacity = "0";
            return;
        }
        var offsetLeft = activeLink.offsetLeft;
        var width = activeLink.offsetWidth;
        pill.style.width = width + "px";
        pill.style.transform = "translate3d(" + offsetLeft + "px, 0, 0)";
        pill.style.opacity = "1";
    }

    function activate(id, force) {
        if (!id || (!force && id === currentActiveId)) return;
        currentActiveId = id;

        var activeLink = null;
        for (var j = 0; j < links.length; j++) {
            var link = links[j];
            var href = link.getAttribute("href") || "";
            var active = href === "#" + id;
            link.classList.toggle("active", active);
            if (active) {
                link.setAttribute("aria-current", "location");
                activeLink = link;
            } else {
                link.removeAttribute("aria-current");
            }
        }
        if (activeLink) {
            movePillTo(activeLink);
        }
    }

    var queued = false;
    function update() {
        queued = false;
        nav.classList.toggle("is-scrolled", window.scrollY > 18);

        if (isProgrammaticScroll || sections.length === 0) return;

        var line = nav.getBoundingClientRect().bottom + 48;
        var current = sections[0];
        for (var k = 0; k < sections.length; k++) {
            if (sections[k].getBoundingClientRect().top <= line) current = sections[k];
        }
        if (window.scrollY > 0 && window.scrollY + window.innerHeight >= document.documentElement.scrollHeight - 4) {
            current = sections[sections.length - 1];
        }
        if (current) activate(current.id, false);
    }

    function schedule() {
        if (!queued) {
            queued = true;
            requestAnimationFrame(update);
        }
    }

    function onResize() {
        var activeLink = nav.querySelector(".landing-nav-link.active");
        if (activeLink) movePillTo(activeLink);
        schedule();
    }

    for (var m = 0; m < links.length; m++) {
        (function (link) {
            link.addEventListener("click", function (e) {
                var href = link.getAttribute("href") || "";
                if (href.charAt(0) !== "#" || href.length <= 1) return;
                var targetId = href.slice(1);
                var targetEl = document.getElementById(targetId);

                if (targetEl) {
                    e.preventDefault();
                    isProgrammaticScroll = true;
                    clearTimeout(scrollLockTimer);
                    scrollLockTimer = setTimeout(function () {
                        isProgrammaticScroll = false;
                    }, 850);

                    activate(targetId, true);

                    targetEl.classList.remove("section-switch-highlight");
                    void targetEl.offsetWidth;
                    targetEl.classList.add("section-switch-highlight");

                    targetEl.scrollIntoView({ behavior: "smooth", block: "start" });
                    history.replaceState(null, "", "#" + targetId);
                }

                var bs = window["bootstrap"];
                if (navContainer && navContainer.classList.contains("show") && bs && bs.Collapse) {
                    bs.Collapse.getOrCreateInstance(navContainer).hide();
                }
            });
        })(links[m]);
    }

    var brandLinks = document.querySelectorAll(".landing-brand, .landing-footer-brand");
    for (var n = 0; n < brandLinks.length; n++) {
        brandLinks[n].addEventListener("click", function (e) {
            var link = e.currentTarget;
            if (e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey || e.defaultPrevented ||
                (link.getAttribute("target") || "").toLowerCase() === "_blank") return;

            e.preventDefault();
            if (window.scrollY <= 0) return;

            isProgrammaticScroll = true;
            clearTimeout(scrollLockTimer);
            scrollLockTimer = setTimeout(function () {
                isProgrammaticScroll = false;
            }, 850);

            activate("home", true);

            var behavior = window.matchMedia("(prefers-reduced-motion: reduce)").matches ? "auto" : "smooth";
            window.scrollTo({ top: 0, left: 0, behavior: behavior });

            if (window.location.hash) {
                history.replaceState(null, "", window.location.pathname + window.location.search);
            }

            var bs = window["bootstrap"];
            if (navContainer && navContainer.classList.contains("show") && bs && bs.Collapse) {
                bs.Collapse.getOrCreateInstance(navContainer).hide();
            }
        });
    }

    window.addEventListener("scroll", schedule, { passive: true });
    window.addEventListener("resize", onResize);
    window.addEventListener("hashchange", schedule);
    if (document.fonts && document.fonts.ready) {
        document.fonts.ready.then(function () {
            var activeLink = nav.querySelector(".landing-nav-link.active");
            if (activeLink) movePillTo(activeLink);
            schedule();
        });
    }
    schedule();
});

// Reveal sections smoothly when entering viewport
document.addEventListener("DOMContentLoaded", function () {
    if (!("IntersectionObserver" in window) ||
        window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;

    var targets = document.querySelectorAll(".landing-page .landing-section, .landing-page .landing-workflow, .landing-page .landing-cta");
    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) return;
            entry.target.classList.add("is-visible");
            observer.unobserve(entry.target);
        });
    }, { threshold: 0.08 });

    targets.forEach(function (section) {
        if (section.getBoundingClientRect().top >= window.innerHeight * 0.92) {
            section.classList.add("reveal-ready");
            observer.observe(section);
        } else {
            section.classList.add("is-visible");
        }
    });
});

// Pure AJAX Submit for Landing Page Contact Form -> Popup Confirmation Modal (Never navigates away)
document.addEventListener("DOMContentLoaded", function () {
    var container = document.getElementById("landingContactForm");
    var submitBtn = document.getElementById("landingContactSubmit");
    if (!container || !submitBtn) return;

    var errorBox = document.getElementById("landingContactError");
    var modalEl = document.getElementById("contactSentModal");
    var modalBody = document.getElementById("contactSentModalBody");
    var emailInput = document.getElementById("GuestContactEmail");
    var msgInput = document.getElementById("GuestContactMessage");

    async function sendContactMessage() {
        if (errorBox) {
            errorBox.classList.add("d-none");
            errorBox.textContent = "";
        }

        var emailVal = emailInput ? emailInput.value.trim() : "";
        var msgVal = msgInput ? msgInput.value.trim() : "";

        if (!emailVal || (emailInput && !emailInput.checkValidity())) {
            if (errorBox) {
                errorBox.textContent = "Please enter a valid email address.";
                errorBox.classList.remove("d-none");
            }
            if (emailInput) emailInput.focus();
            return;
        }

        if (msgVal.length < 10) {
            if (errorBox) {
                errorBox.textContent = "Please write a message of at least 10 characters.";
                errorBox.classList.remove("d-none");
            }
            if (msgInput) msgInput.focus();
            return;
        }

        var origHtml = submitBtn.innerHTML;
        submitBtn.classList.add("is-processing");
        submitBtn.disabled = true;
        submitBtn.innerHTML =
            '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span>' +
            "<span>Sending message...</span>";
        document.body.classList.add("is-submitting");

        try {
            var formData = new FormData();
            container.querySelectorAll("input, textarea").forEach(function (field) {
                if (field.name) {
                    formData.append(field.name, field.value);
                }
            });

            var endpoint = container.getAttribute("data-endpoint") || "/Contact";
            var response = await fetch(endpoint, {
                method: "POST",
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "Accept": "application/json"
                },
                body: formData
            });

            var data = null;
            try {
                data = await response.json();
            } catch (_) {
                data = null;
            }

            if (response.ok && data && data.success) {
                if (emailInput) emailInput.value = "";
                if (msgInput) msgInput.value = "";
                if (modalBody && data.message) {
                    modalBody.textContent = data.message;
                }
                if (modalEl && window.bootstrap && window.bootstrap.Modal) {
                    window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
                } else {
                    alert(data.message || "Your message has been sent to the administrators.");
                }
            } else {
                var errMsg = (data && data.message) || "Could not send your message. Please try again.";
                if (errorBox) {
                    errorBox.textContent = errMsg;
                    errorBox.classList.remove("d-none");
                }
            }
        } catch (err) {
            if (errorBox) {
                errorBox.textContent = "Network error while sending your message. Please check your connection.";
                errorBox.classList.remove("d-none");
            }
        } finally {
            document.body.classList.remove("is-submitting");
            submitBtn.classList.remove("is-processing");
            submitBtn.disabled = false;
            submitBtn.innerHTML = origHtml;
        }
    }

    submitBtn.addEventListener("click", sendContactMessage);

    if (emailInput) {
        emailInput.addEventListener("keydown", function (e) {
            if (e.key === "Enter") {
                e.preventDefault();
                sendContactMessage();
            }
        });
    }
});
