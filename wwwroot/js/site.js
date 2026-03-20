document.addEventListener("DOMContentLoaded", () => {
  const alerts = document.querySelectorAll(".flash-alert");
  alerts.forEach((alert) => {
    window.setTimeout(() => {
      const closeButton = alert.querySelector(".btn-close");
      closeButton?.click();
    }, 4000);
  });
});
