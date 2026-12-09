// Clinic System - small front-end helpers (no framework needed)
(function () {
  "use strict";

  // Mobile sidebar open / close
  var burger = document.getElementById("navToggle");
  var closeBtn = document.getElementById("navClose");
  function setNav(open) {
    document.body.classList.toggle("nav-open", open);
    if (burger) burger.setAttribute("aria-expanded", open ? "true" : "false");
  }
  if (burger) burger.addEventListener("click", function () { setNav(!document.body.classList.contains("nav-open")); });
  if (closeBtn) closeBtn.addEventListener("click", function () { setNav(false); });
  document.addEventListener("keydown", function (e) { if (e.key === "Escape") setNav(false); });
  document.addEventListener("click", function (e) {
    if (document.body.classList.contains("nav-open") && !e.target.closest(".rail") && !e.target.closest("#navToggle")) setNav(false);
  });

  // Dismiss flash messages
  document.querySelectorAll("[data-dismiss-flash]").forEach(function (btn) {
    btn.addEventListener("click", function () { btn.closest(".flash").remove(); });
  });

  // Show / hide password
  document.querySelectorAll("[data-toggle-password]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var input = btn.parentElement.querySelector("input");
      var show = input.type === "password";
      input.type = show ? "text" : "password";
      btn.textContent = show ? "Hide" : "Show";
      btn.setAttribute("aria-pressed", show ? "true" : "false");
    });
  });

  // Demo accounts on the login page: click to fill the form
  document.querySelectorAll("[data-fill-email]").forEach(function (btn) {
    btn.addEventListener("click", function () {
      var email = document.querySelector("input[name='Email']");
      var pass = document.querySelector("input[name='Password']");
      if (email) email.value = btn.getAttribute("data-fill-email");
      if (pass) { pass.value = btn.getAttribute("data-fill-password"); pass.focus(); }
    });
  });

  // Stop double submits: after every other handler (validation, confirm dialogs) has run,
  // disable the submit buttons only if the form is really being sent.
  document.querySelectorAll("form").forEach(function (form) {
    form.addEventListener("submit", function (e) {
      setTimeout(function () {
        if (e.defaultPrevented) return;
        form.querySelectorAll("button[type='submit']").forEach(function (b) { b.disabled = true; });
      }, 0);
    });
  });

  // Auto-submit filter selects marked data-autosubmit
  document.querySelectorAll("select[data-autosubmit]").forEach(function (s) {
    s.addEventListener("change", function () { s.form.submit(); });
  });

  // Auto-fade success messages after a few seconds (errors stay)
  document.querySelectorAll(".flash-ok").forEach(function (el) {
    setTimeout(function () { if (el.isConnected) el.remove(); }, 7000);
  });
})();
