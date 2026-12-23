/* VillaHub client interactions */
(function () {
    "use strict";

    function ready(fn) {
        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", fn);
        } else {
            fn();
        }
    }

    function storageGet(storage, key) {
        try {
            return storage.getItem(key);
        } catch (err) {
            return null;
        }
    }

    function storageSet(storage, key, value) {
        try {
            storage.setItem(key, value);
        } catch (err) {
            /* Storage may be unavailable; interactions still work without persistence. */
        }
    }

    ready(function () {
        initHeader();
        initNav();
        initAlerts();
        initFormEnhancements();
        initGallery();
        initPasswordToggles();
        initPasswordStrength();
        initOtpWidgets();
        initCountdowns();
        initResendCooldowns();
        initBookingEstimator();
        initPopovers();
    });

    function initHeader() {
        var header = document.querySelector("[data-site-header]");
        if (!header) {
            return;
        }

        var update = function () {
            header.classList.toggle("is-scrolled", window.scrollY > 8);
        };
        update();
        window.addEventListener("scroll", update, { passive: true });
    }

    function initNav() {
        var toggle = document.querySelector("[data-nav-toggle]");
        var nav = document.querySelector("[data-nav]");
        if (!toggle || !nav) {
            return;
        }

        toggle.addEventListener("click", function () {
            var open = nav.classList.toggle("is-open");
            toggle.setAttribute("aria-expanded", open ? "true" : "false");
        });

        nav.querySelectorAll("a").forEach(function (link) {
            link.addEventListener("click", function () {
                nav.classList.remove("is-open");
                toggle.setAttribute("aria-expanded", "false");
            });
        });
    }

    function initAlerts() {
        document.addEventListener("click", function (event) {
            var close = event.target.closest("[data-alert-close]");
            if (!close) {
                return;
            }
            var alert = close.closest("[data-alert]");
            if (alert) {
                alert.remove();
            }
        });
    }

    function initFormEnhancements() {
        document.querySelectorAll("form").forEach(function (form) {
            var isLogout = form.classList.contains("logout-form");
            if (isLogout) {
                return;
            }

            form.addEventListener("submit", function (event) {
                if (form.dataset.submitting === "true") {
                    event.preventDefault();
                    return;
                }

                var confirmText = form.getAttribute("data-confirm");
                if (confirmText && !window.confirm(confirmText)) {
                    event.preventDefault();
                    return;
                }

                form.dataset.submitting = "true";

                window.setTimeout(function () {
                    if (event.defaultPrevented) {
                        form.dataset.submitting = "";
                        return;
                    }

                    var button = form.querySelector('button[type="submit"]');
                    if (button && !button.disabled) {
                        button.disabled = true;
                        button.classList.add("is-loading");
                        button.setAttribute("aria-busy", "true");
                    }
                }, 0);
            });
        });

        // If the browser restores a page from the back/forward cache, re-enable buttons.
        window.addEventListener("pageshow", function (event) {
            if (!event.persisted) {
                return;
            }
            document.querySelectorAll("form").forEach(function (form) {
                form.dataset.submitting = "";
                form.querySelectorAll('button[type="submit"]').forEach(function (button) {
                    button.disabled = false;
                    button.classList.remove("is-loading");
                    button.removeAttribute("aria-busy");
                });
            });
        });
    }

    function initGallery() {
        document.querySelectorAll("[data-gallery]").forEach(function (gallery) {
            var main = gallery.querySelector("[data-gallery-main]");
            var counter = gallery.querySelector("[data-gallery-count]");
            var thumbs = Array.prototype.slice.call(gallery.querySelectorAll("[data-gallery-thumb]"));
            if (!main || thumbs.length === 0) {
                return;
            }

            thumbs.forEach(function (thumb, index) {
                thumb.addEventListener("click", function () {
                    var src = thumb.getAttribute("data-src");
                    if (!src) {
                        return;
                    }
                    main.src = src;
                    if (thumb.getAttribute("data-alt")) {
                        main.alt = thumb.getAttribute("data-alt");
                    }
                    thumbs.forEach(function (item) {
                        item.classList.remove("is-active");
                        item.removeAttribute("aria-current");
                    });
                    thumb.classList.add("is-active");
                    thumb.setAttribute("aria-current", "true");
                    if (counter) {
                        counter.textContent = (index + 1) + " / " + thumbs.length;
                    }
                });
            });
        });
    }

    function initPasswordToggles() {
        document.querySelectorAll("[data-password-toggle]").forEach(function (button) {
            button.addEventListener("click", function () {
                var input = document.getElementById(button.getAttribute("data-target") || "");
                if (!input) {
                    return;
                }
                var show = input.type === "password";
                input.type = show ? "text" : "password";
                button.textContent = show ? "Hide" : "Show";
                button.setAttribute("aria-label", show ? "Hide password" : "Show password");
                button.setAttribute("aria-pressed", show ? "true" : "false");
            });
        });
    }

    function initPasswordStrength() {
        var meters = document.querySelectorAll("[data-password-strength]");
        if (meters.length === 0) {
            return;
        }

        var rules = {
            length: function (value) { return value.length >= 8; },
            upper: function (value) { return /[A-Z]/.test(value); },
            lower: function (value) { return /[a-z]/.test(value); },
            number: function (value) { return /[0-9]/.test(value); },
            special: function (value) { return /[^A-Za-z0-9\s]/.test(value); }
        };
        var labels = ["Too weak", "Too weak", "Fair", "Good", "Strong", "Very strong"];

        meters.forEach(function (meter) {
            var input = document.getElementById(meter.getAttribute("data-input") || "");
            if (!input) {
                return;
            }
            var bar = meter.querySelector("[data-strength-bar]");
            var label = meter.querySelector("[data-strength-label]");
            var items = Array.prototype.slice.call(meter.querySelectorAll("[data-rule]"));

            var update = function () {
                var value = input.value || "";
                var score = 0;
                items.forEach(function (item) {
                    var rule = item.getAttribute("data-rule");
                    var test = rules[rule];
                    var met = test ? test(value) : false;
                    if (met) {
                        score++;
                    }
                    item.classList.toggle("is-met", met);
                });

                meter.setAttribute("data-score", String(score));
                if (bar) {
                    bar.style.width = Math.round((score / 5) * 100) + "%";
                }
                if (label) {
                    label.textContent = labels[score] || "Too weak";
                }
            };

            input.addEventListener("input", update);
            update();
        });
    }

    function initOtpWidgets() {
        document.querySelectorAll("[data-otp]").forEach(function (widget) {
            var boxes = Array.prototype.slice.call(widget.querySelectorAll("[data-otp-box]"));
            var hidden = widget.querySelector("[data-otp-input]");
            if (boxes.length === 0 || !hidden) {
                return;
            }

            var notify = function () {
                hidden.dispatchEvent(new Event("input", { bubbles: true }));
                hidden.dispatchEvent(new Event("change", { bubbles: true }));
            };

            var sync = function (focusIndex) {
                var value = boxes.map(function (box) { return box.value; }).join("").replace(/\D/g, "").slice(0, boxes.length);
                boxes.forEach(function (box, index) {
                    box.value = value[index] || "";
                    box.classList.toggle("is-filled", box.value !== "");
                });
                hidden.value = value;
                notify();
                if (typeof focusIndex === "number") {
                    var next = boxes[Math.min(focusIndex, boxes.length - 1)];
                    if (next) {
                        next.focus();
                        // Select any existing digit so typing replaces it instead of hitting maxlength="1".
                        if (next.select) {
                            next.select();
                        }
                    }
                }
                return value;
            };

            var fill = function (raw) {
                var digits = String(raw || "").replace(/\D/g, "").slice(0, boxes.length);
                boxes.forEach(function (box, index) {
                    box.value = digits[index] || "";
                    box.classList.toggle("is-filled", box.value !== "");
                });
                hidden.value = digits;
                notify();
                var focusIndex = Math.min(digits.length, boxes.length - 1);
                boxes[focusIndex].focus();
            };

            boxes.forEach(function (box, index) {
                box.addEventListener("input", function () {
                    var digit = box.value.replace(/\D/g, "").slice(-1);
                    box.value = digit;
                    boxes[index].classList.toggle("is-filled", digit !== "");
                    if (digit) {
                        if (index < boxes.length - 1) {
                            boxes[index + 1].focus();
                        } else {
                            box.blur();
                        }
                    }
                    sync(index + (digit ? 1 : 0));
                });

                box.addEventListener("keydown", function (event) {
                    if (event.key === "Backspace") {
                        if (box.value) {
                            box.value = "";
                            box.classList.remove("is-filled");
                            sync();
                        } else if (index > 0) {
                            event.preventDefault();
                            boxes[index - 1].focus();
                            boxes[index - 1].value = "";
                            boxes[index - 1].classList.remove("is-filled");
                            sync();
                        }
                    } else if (event.key === "ArrowLeft" && index > 0) {
                        event.preventDefault();
                        boxes[index - 1].focus();
                    } else if (event.key === "ArrowRight" && index < boxes.length - 1) {
                        event.preventDefault();
                        boxes[index + 1].focus();
                    }
                });

                box.addEventListener("paste", function (event) {
                    var text = (event.clipboardData || window.clipboardData).getData("text");
                    if (text) {
                        event.preventDefault();
                        fill(text);
                    }
                });

                box.addEventListener("focus", function () {
                    box.select();
                });
            });

            // Sync the hidden input again right before submitting, and validate it through jQuery if present.
            var form = widget.closest("form");
            if (form) {
                form.addEventListener("submit", function () {
                    sync();
                });
            }

            if (hidden.value) {
                fill(hidden.value);
            } else {
                boxes[0].focus();
            }
        });
    }

    function initCountdowns() {
        document.querySelectorAll("[data-countdown]").forEach(function (element) {
            var minutes = parseInt(element.getAttribute("data-minutes") || "10", 10);
            var key = element.getAttribute("data-key") || "default";
            var storageKey = "villahub.otp.expiry." + key;
            var now = Date.now();
            var expiresAt = parseInt(storageGet(window.sessionStorage, storageKey) || "0", 10);

            if (!expiresAt || isNaN(expiresAt)) {
                expiresAt = now + minutes * 60 * 1000;
                storageSet(window.sessionStorage, storageKey, String(expiresAt));
            }

            var timeLabel = element.querySelector("[data-countdown-time]");
            var wrapper = element;

            var tick = function () {
                var remaining = Math.max(0, Math.round((expiresAt - Date.now()) / 1000));
                if (remaining <= 0) {
                    wrapper.classList.add("is-expired");
                    if (timeLabel) {
                        timeLabel.textContent = "Expired";
                    }
                    var note = wrapper.closest(".otp-meta");
                    if (note) {
                        var text = note.querySelector("[data-expiry-note]");
                        if (text) {
                            text.textContent = "This code has expired. Request a new one.";
                        }
                    }
                    window.clearInterval(timer);
                    return;
                }

                wrapper.classList.remove("is-expired");
                var mins = Math.floor(remaining / 60);
                var secs = remaining % 60;
                if (timeLabel) {
                    timeLabel.textContent = mins + ":" + (secs < 10 ? "0" : "") + secs;
                }
            };

            var timer = window.setInterval(tick, 1000);
            tick();
        });
    }

    function initResendCooldowns() {
        document.querySelectorAll("[data-resend-form]").forEach(function (form) {
            var button = form.querySelector("[data-resend-button]");
            var label = form.querySelector("[data-cooldown-label]");
            if (!button) {
                return;
            }

            var seconds = parseInt(form.getAttribute("data-cooldown-seconds") || "60", 10);
            var key = form.getAttribute("data-cooldown-key") || "default";
            var storageKey = "villahub.resend." + key;
            var originalText = button.textContent;

            var render = function (remaining) {
                if (remaining > 0) {
                    button.disabled = true;
                    button.textContent = originalText + " in " + remaining + "s";
                    if (label) {
                        label.textContent = "You can request a new code in " + remaining + " seconds.";
                    }
                } else {
                    button.disabled = false;
                    button.textContent = originalText;
                    if (label) {
                        label.textContent = "Didn't receive it?";
                    }
                }
            };

            var startTimer = function () {
                var expiresAt = parseInt(storageGet(window.sessionStorage, storageKey) || "0", 10);
                if (!expiresAt || isNaN(expiresAt)) {
                    render(0);
                    return;
                }

                var tick = function () {
                    var remaining = Math.max(0, Math.ceil((expiresAt - Date.now()) / 1000));
                    render(remaining);
                    if (remaining <= 0) {
                        window.clearInterval(timer);
                    }
                };
                var timer = window.setInterval(tick, 1000);
                tick();
            };

            form.addEventListener("submit", function (event) {
                if (button.disabled) {
                    event.preventDefault();
                    return;
                }
                storageSet(window.sessionStorage, storageKey, String(Date.now() + seconds * 1000));
                var resetKey = form.getAttribute("data-reset-countdown-key");
                if (resetKey) {
                    var minutes = parseInt(form.getAttribute("data-countdown-minutes") || "10", 10);
                    storageSet(window.sessionStorage, "villahub.otp.expiry." + resetKey, String(Date.now() + minutes * 60 * 1000));
                }
            });

            startTimer();
        });
    }

    function initBookingEstimator() {
        var form = document.getElementById("bookingForm");
        if (!form) {
            return;
        }

        var priceBox = form.querySelector("[data-price]") || document.getElementById("pricePreview");
        var price = parseFloat(priceBox ? priceBox.getAttribute("data-price") : "0") || 0;
        var checkIn = form.querySelector("#Booking_CheckIn");
        var checkOut = form.querySelector("#Booking_CheckOut");
        var total = form.querySelector("[data-estimated-total]") || document.getElementById("estimatedTotal");
        var nightsLabel = form.querySelector("[data-estimated-nights]");
        var nightlyTotal = form.querySelector("[data-nightly-total]");
        var summary = form.querySelector("[data-price-breakdown]");

        var parseDate = function (value) {
            var parts = String(value || "").split("-");
            if (parts.length !== 3) {
                return null;
            }
            return Date.UTC(parseInt(parts[0], 10), parseInt(parts[1], 10) - 1, parseInt(parts[2], 10));
        };

        var addDays = function (date, days) {
            var next = new Date(date.getTime());
            next.setUTCDate(next.getUTCDate() + days);
            return next.toISOString().slice(0, 10);
        };

        var money = function (value) {
            return "$" + value.toFixed(2);
        };

        var update = function () {
            if (!checkIn || !checkOut || !total) {
                return;
            }

            var start = parseDate(checkIn.value);
            var end = parseDate(checkOut.value);

            if (checkIn.value) {
                checkOut.min = addDays(new Date(start), 1);
                if (checkOut.value && end <= start) {
                    checkOut.value = addDays(new Date(start), 2);
                    end = parseDate(checkOut.value);
                }
            }

            if (start === null || end === null) {
                total.textContent = "$0.00";
                if (nightlyTotal) {
                    nightlyTotal.textContent = "$0.00";
                }
                if (nightsLabel) {
                    nightsLabel.textContent = "Select dates";
                }
                if (summary) {
                    summary.hidden = true;
                }
                return;
            }

            var nights = Math.round((end - start) / 86400000);
            if (nights > 0) {
                total.textContent = money(nights * price);
                if (nightlyTotal) {
                    nightlyTotal.textContent = money(nights * price);
                }
                if (nightsLabel) {
                    nightsLabel.textContent = nights + " night" + (nights === 1 ? "" : "s");
                }
                if (summary) {
                    summary.hidden = false;
                }
            } else {
                total.textContent = "$0.00";
                if (nightlyTotal) {
                    nightlyTotal.textContent = "$0.00";
                }
                if (nightsLabel) {
                    nightsLabel.textContent = "Check-out must be after check-in";
                }
            }
        };

        if (checkIn) {
            checkIn.addEventListener("change", update);
        }
        if (checkOut) {
            checkOut.addEventListener("change", update);
        }
        update();
    }

    function initPopovers() {
        document.addEventListener("click", function (event) {
            document.querySelectorAll(".filter-popover[open]").forEach(function (popover) {
                if (!popover.contains(event.target)) {
                    popover.removeAttribute("open");
                }
            });
        });

        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape") {
                document.querySelectorAll(".filter-popover[open]").forEach(function (popover) {
                    popover.removeAttribute("open");
                });
            }
        });
    }
})();
