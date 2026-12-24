// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

$(function () {
  $("#selectAll").on("change", function () {
    $(".row-checkbox").prop("checked", this.checked);
  });

  $(".row-checkbox").on("change", function () {
    const allChecked =
      $(".row-checkbox").length === $(".row-checkbox:checked").length;
    $("#selectAll").prop("checked", allChecked);
  });
});

$(function () {
  function updateToolbarButtons() {
    const anyChecked = $(".row-checkbox:checked").length > 0;
    $(".selection-action").prop("disabled", !anyChecked);
  }

  $("#selectAll").on("change", function () {
    $(".row-checkbox").prop("checked", this.checked);
    updateToolbarButtons();
  });

  $(".row-checkbox").on("change", function () {
    const allChecked =
      $(".row-checkbox").length > 0 &&
      $(".row-checkbox").length === $(".row-checkbox:checked").length;
    $("#selectAll").prop("checked", allChecked);
    updateToolbarButtons();
  });

  updateToolbarButtons();
});
