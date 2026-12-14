(($) => {
  const token = $("input[name=__RequestVerificationToken]").first().val();
  const section = $(".admin").data("section");
  const notify = (text) => $(".notice").text(text);
  let busy = false,
    dirty = false;
  window.addEventListener("beforeunload", (e) => {
    if (dirty) {
      e.preventDefault();
      e.returnValue = true;
    }
  });
  function send(path, data, method = "POST", version = "", destination = "") {
    if (busy) return;
    busy = true;
    notify("Saving…");
    const file = data instanceof FormData;
    $.ajax({
      url: "/api/v1/" + path,
      method,
      headers: { "X-CSRF": token, "If-Match": version },
      data: file ? data : JSON.stringify(data),
      contentType: file ? false : "application/json",
      processData: false,
      timeout: 45000,
    })
      .done(() => {
        dirty = false;
        if (destination) location.assign(destination);
        else location.reload();
      })
      .fail((r) => {
        busy = false;
        notify(
          r.status === 401
            ? "Check your credentials or sign in again."
            : r.status === 412
              ? "This entry changed. Reload before editing."
              : r.status === 429
                ? "Too many attempts. Try again later."
                : r.status === 503
                  ? "Service or PDF scanner unavailable."
                  : Object.values(r.responseJSON?.errors || {})
                      .flat()
                      .join(" ") ||
                    "Request rejected. Check the fields and asset approval. HTTP " +
                      r.status,
        );
      });
  }
  $("#login,#password").on("submit", function (e) {
    e.preventDefault();
    const data = Object.fromEntries(new FormData(this));
    delete data.__RequestVerificationToken;
    if (this.id === "login")
      send("auth/login", data, "POST", "", "/admin/dashboard");
    else send("admin/password", data, "POST", "", "/admin/login");
  });
  $("#logout").on("click", () => {
    if (!dirty || confirm("Discard unsaved edits?"))
      send("auth/logout", {}, "POST", "", "/admin/login");
  });
  $("#upload").on("submit", function (e) {
    e.preventDefault();
    send("admin/assets", new FormData(this));
  });
  $("[data-approve]").on("click", function () {
    if (confirm("Reviewed and safe for public release?"))
      send("admin/assets/" + this.dataset.approve + "/approve", {});
  });
  $("[data-message]").on("click", function () {
    const path = "admin/messages/" + $(this).closest("article").data("id"),
      status = this.dataset.message;
    if (status === "Delete") {
      if (confirm("Permanently delete this message?"))
        send(path + "?confirm=true", null, "DELETE");
    } else send(path, { status }, "PATCH");
  });
  function fields(form) {
    const data = {};
    for (const el of form.elements) {
      const k = el.name;
      if (!k || k.startsWith("__")) continue;
      const value = el.value.trim();
      if (el.type === "checkbox") data[k] = el.checked;
      else if (el.type === "number") data[k] = Number(value);
      else if (k === "tags" || k === "labels")
        data[k] = value.split(",").map((v) => v.trim());
      else if (k === "github" || k === "linkedin") {
        data.links ??= {};
        if (value) data.links[k] = value;
      } else if (value) data[k] = value;
    }
    return data;
  }
  function preview(form) {
    const out = $(form).find(".preview").empty();
    for (const [k, v] of Object.entries(fields(form)))
      $("<p>")
        .text(
          k + " · " + (typeof v === "object" ? Object.values(v).join(", ") : v),
        )
        .appendTo(out);
  }
  $(".editor")
    .each(function () {
      preview(this);
    })
    .on("input change", function () {
      dirty = true;
      $(this).find("[data-op]").prop("disabled", true);
      preview(this);
    })
    .on("submit", function (e) {
      e.preventDefault();
      const id = this.dataset.id;
      send(
        "admin/" + section + (id ? "/" + id : ""),
        fields(this),
        id ? "PUT" : "POST",
        this.dataset.version,
      );
    });
  $("[data-revision]").on("click", function () {
    const op = this.dataset.op;
    if (confirm(op + " this revision?"))
      send(
        "admin/revisions/" + this.dataset.revision + "/" + op,
        {},
        "POST",
        this.form.dataset.version,
      );
  });
  if (location.hash)
    document.getElementById(location.hash.slice(1))?.scrollIntoView();
})(jQuery);
