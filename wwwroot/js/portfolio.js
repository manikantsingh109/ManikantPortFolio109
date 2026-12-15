(($) => {
  const light = () => {
    const isLight = $("html").hasClass("light");
    if ($("#themeIcon").length)
      $("#themeIcon").attr("class", isLight ? "bi bi-moon" : "bi bi-sun");
    else $("#theme").text(isLight ? "☾" : "☼");
  };
  $("#mainNav a").on("click", () => {
    bootstrap.Collapse.getInstance(document.getElementById("mainNav"))?.hide();
  });
  const spyTargets = ["#work", "#experience", "#skills", "#about", "#contact"]
    .map((id) => document.querySelector(id))
    .filter(Boolean);
  if (spyTargets.length && "IntersectionObserver" in window) {
    const spy = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          if (!entry.isIntersecting) continue;
          const href = "/#" + entry.target.id;
          $("#mainNav .nav-link").each(function () {
            $(this).toggleClass("active", this.getAttribute("href") === href);
          });
        }
      },
      { rootMargin: "-30% 0px -55% 0px" },
    );
    spyTargets.forEach((el) => spy.observe(el));
  }
  light();
  $("#theme").on("click", () => {
    $("html").toggleClass("light");
    localStorage.setItem(
      "theme",
      $("html").hasClass("light") ? "light" : "dark",
    );
    light();
  });
  function menu(open) {
    $("#site-nav").toggleClass("open", open);
    $("#menu")
      .attr("aria-expanded", String(open))
      .text(open ? "×" : "☰");
  }
  $("#menu").on("click", () => menu(!$("#site-nav").hasClass("open")));
  $("#site-nav a").on("click", () => menu(false));
  $(document).on("keydown", (e) => {
    if (e.key === "Escape" && $("#site-nav").hasClass("open")) {
      menu(false);
      $("#menu").trigger("focus");
    }
  });
  function filter(category) {
    $(".filters button").each(function () {
      $(this).toggleClass("active", this.dataset.filter === category).attr("aria-pressed", String(this.dataset.filter === category));
    });
    $("article[data-category]").each(function () {
      this.hidden = category !== "All" && this.dataset.category !== category;
    });
    sessionStorage.setItem("filter", category);
  }
  $(".filters button").on("click", function () {
    filter(this.dataset.filter);
  });
  if ($(".filters").length) {
    filter(sessionStorage.getItem("filter") || "All");
    if (
      performance.getEntriesByType("navigation")[0]?.type === "back_forward" &&
      history.state?.scroll
    )
      window.scrollTo({ top: history.state.scroll, behavior: "instant" });
    $("article a").on("click", () =>
      history.replaceState({ scroll: scrollY }, ""),
    );
  }
  window.addEventListener("pageshow", (e) => {
    if (e.persisted) location.reload();
  });
  const post = (path, data) =>
    $.ajax({
      url: "/api/v1/" + path,
      method: "POST",
      contentType: "application/json",
      data: JSON.stringify(data),
      timeout: 15000,
    });
  $("#hero-run,#run").on("click", () => {
    if ($("#run").prop("disabled")) return;
    if ($("#demo").length) {
      $("#response").text(
        JSON.stringify($("#response").data("example"), null, 2),
      );
      $("#api [role=status]").text("Demo · Example response");
      $("#copy").prop("hidden", false);
      return;
    }
    const start = performance.now();
    $("#run").prop("disabled", true).text("Loading…");
    $("#copy").prop("hidden", true).text("Copy");
    $.ajax({ url: "/api/v1/profile", dataType: "json", timeout: 10000 })
      .done((data, _, r) => {
        $("#response").text(JSON.stringify(data, null, 2));
        $("#api [role=status]").text(
          r.status + " OK · " + Math.round(performance.now() - start) + " ms",
        );
      })
      .fail((r) => {
        $("#response").text(
          JSON.stringify($("#response").data("example"), null, 2),
        );
        $("#api [role=status]").text(
          (r.status || "Offline or timeout") + " · Example response",
        );
      })
      .always(() => {
        $("#run").prop("disabled", false).text("Retry");
        $("#copy").prop("hidden", false);
      });
  });
  $("#copy").on("click", async () => {
    try {
      await navigator.clipboard.writeText($("#response").text());
      $("#copy").text("Copied");
    } catch {
      $("#api [role=status]").text("Select the response to copy manually");
    }
  });
  let last = "",
    id;
  $("#enquiry").on("submit", function (e) {
    e.preventDefault();
    const form = $(this),
      status = form.find("p"),
      fieldset = form.find("fieldset");
    if ($("#demo").length) {
      status.text("Demo mode · Messages disabled");
      return;
    }
    if (fieldset.prop("disabled")) return;
    const data = Object.fromEntries(
      [...new FormData(this)].map(([k, v]) => [k, v.trim()]),
    );
    if (
      data.name.length < 2 ||
      data.subject.length < 3 ||
      data.body.length < 10 ||
      !/^\S+@\S+\.\S+$/.test(data.email)
    ) {
      status.text("Check name, email, subject and message length.");
      return;
    }
    const key = JSON.stringify(data);
    if (last !== key) {
      id = crypto.randomUUID();
      last = key;
    }
    fieldset.prop("disabled", true);
    status.text("Sending…");
    post("contact", { ...data, requestId: id })
      .done((r) => {
        const ref = r?.reference ? " (Ref: " + String(r.reference).slice(0, 8).toUpperCase() + ")" : "";
        status.text("Thanks, your message was received" + ref);
        this.reset();
        last = "";
      })
      .fail((r) =>
        status.text(
          r.status === 429
            ? "Too many attempts. Try later."
            : "Delivery unconfirmed. Retry with the same details.",
        ),
      )
      .always(() => fieldset.prop("disabled", false));
  });
  $(".question").on("click", function () {
    $("#ask textarea").val(this.textContent);
  });
  $("#ask").on("submit", function (e) {
    e.preventDefault();
    const btn = $(this).find("button").prop("disabled", true),
      out = $("#ask p").text("Thinking…"),
      links = $("#answers").empty();
    function render(list) {
      for (const href of list) {
        if (/^\/(projects\/[a-z0-9-]+|#[a-z]+)$/.test(href))
          $('<a class="d-block">')
            .attr("href", href)
            .text(href)
            .appendTo(links);
      }
    }
    post("ask", { question: $("#ask textarea").val() })
      .done((r) => {
        out.text(r.answer);
        render(r.links);
      })
      .fail((r) => {
        out.text("Currently unavailable. Browse the case studies.");
        render(r.responseJSON?.links || ["/#work"]);
      })
      .always(() => btn.prop("disabled", false));
  });
  if (
    document.body.dataset.motion === "yes" &&
    !matchMedia("(prefers-reduced-motion: reduce)").matches &&
    !navigator.connection?.saveData &&
    $(".counter").length
  ) {
    const script = document.createElement("script");
    script.src = "/lib/gsap/gsap.min.js";
    script.onload = () => {
      $(".counter").each(function () {
        let label = this.textContent,
          match = label.match(/[\d,]+/);
        if (!match) return;
        this.setAttribute("aria-label", label);
        const n = { value: 0 };
        gsap.to(n, {
          value: Number(match[0].replaceAll(",", "")),
          duration: 0.35,
          onUpdate: () =>
            (this.textContent = label.replace(
              match[0],
              Math.round(n.value).toLocaleString("en-US"),
            )),
          onComplete: () => (this.textContent = label),
        });
      });
      window.addEventListener(
        "pagehide",
        () => gsap.globalTimeline.clear(),
        { once: true },
      );
    };
    document.head.append(script);
  }
})(jQuery);
