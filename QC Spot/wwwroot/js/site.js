// Find parking: changing the sort submits its form right away. The Apply button next to it is hidden
// once this script runs and stays as the fallback when JavaScript is off.
document.documentElement.classList.add("js");

document.querySelectorAll("select[data-autosubmit]").forEach(function (select) {
    select.addEventListener("change", function () {
        select.form.submit();
    });
});
