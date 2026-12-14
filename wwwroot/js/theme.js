document.documentElement.classList.toggle(
  "light",
  (localStorage.getItem("theme") ||
    (matchMedia("(prefers-color-scheme:light)").matches ? "light" : "dark")) ===
    "light",
);
