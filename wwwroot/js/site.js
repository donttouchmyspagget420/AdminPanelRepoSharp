function getUniqIdValue() {
  if (window.crypto && typeof window.crypto.randomUUID === "function") {
    return window.crypto.randomUUID();
  }
  return (
    "id-" +
    Date.now().toString(36) +
    "-" +
    Math.random().toString(36).slice(2, 10)
  );
}
window.getUniqIdValue = getUniqIdValue;

$(function () {
  const $selectAll = $("#selectAll");
  const $rowCheckboxes = $(".row-checkbox");

  function updateSelectionState() {
    const total = $rowCheckboxes.length;
    const checked = $rowCheckboxes.filter(":checked").length;

    $selectAll.prop("checked", total > 0 && checked === total);
    $selectAll.prop("indeterminate", checked > 0 && checked < total);
    $(".selection-action").prop("disabled", checked === 0);
  }

  $rowCheckboxes.each(function () {
    if (!this.id) {
      this.id = getUniqIdValue();
    }
  });

  $selectAll.on("change", function () {
    $rowCheckboxes.prop("checked", this.checked);
    updateSelectionState();
  });

  $rowCheckboxes.on("change", updateSelectionState);
  updateSelectionState();

  if (window.bootstrap && typeof window.bootstrap.Tooltip === "function") {
    document
      .querySelectorAll('[data-bs-toggle="tooltip"]')
      .forEach(function (element) {
        new bootstrap.Tooltip(element, { animation: false });
      });
  }

  const confirmModalElement = document.getElementById("confirmModal");
  if (confirmModalElement && window.bootstrap) {
    const confirmModal =
      bootstrap.Modal.getOrCreateInstance(confirmModalElement);
    const confirmBody = document.getElementById("confirmModalBody");
    const confirmButton = document.getElementById("confirmModalSubmit");
    let pendingButton = null;

    $("[data-confirm]").on("click", function (event) {
      if (this.disabled) {
        return;
      }

      event.preventDefault();
      pendingButton = this;
      confirmBody.textContent =
        this.getAttribute("data-confirm") || "Are you sure?";
      confirmModal.show();
    });

    confirmButton.addEventListener("click", function () {
      if (!pendingButton) {
        return;
      }

      const button = pendingButton;
      const form = button.form;
      pendingButton = null;
      confirmModal.hide();

      if (!form) {
        return;
      }

      if (typeof form.requestSubmit === "function") {
        form.requestSubmit(button);
      } else {
        button.click();
      }
    });

    confirmModalElement.addEventListener("hidden.bs.modal", function () {
      pendingButton = null;
    });
  }
});
