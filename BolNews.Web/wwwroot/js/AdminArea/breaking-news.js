$(document).ready(function () {

    initializeDataTable();
    initializeSelect2();
    wireDelete();
    wireActivateDeactivate();
    wireBulkDelete();
    wireFilters();

});

function initializeDataTable() {

    if ($.fn.DataTable.isDataTable("#breakingNewsTable")) {
        return;
    }

    $("#breakingNewsTable").DataTable({
        responsive: true,
        pageLength: 25,
        autoWidth: false,
        order: [[4, "asc"]],
        columnDefs: [{ targets: 0, orderable: false, searchable: false }],
        language: {
            search: "",
            searchPlaceholder: "Search..."
        }
    });
}

function initializeSelect2() {

    if ($("#ArticleId").length === 0)
        return;

    $("#ArticleId").select2({

        placeholder: "Search published article...",
        minimumInputLength: 2,
        allowClear: true,

        ajax: {

            url: "/Admin/BreakingNews/SearchArticles",

            dataType: "json",

            delay: 300,

            data: function (params) {

                return {
                    term: params.term
                };

            },

            processResults: function (data) {

                return {
                    results: data
                };

            }

        }

    });

}

function wireDelete() {

    function getAntiForgeryToken() {
        return $("input[name='__RequestVerificationToken']").first().val() || "";
    }

    $(document).on("click", ".deleteBtn", function () {

        let id = $(this).data("id");

        Swal.fire({

            title: "Delete Breaking News?",
            text: "This action cannot be undone.",
            icon: "warning",
            showCancelButton: true,
            confirmButtonColor: "#dc3545",
            confirmButtonText: "Delete"

        }).then(function (result) {

            if (!result.isConfirmed)
                return;

            $.ajax({

                url: "/Admin/BreakingNews/Delete/" + id,
                type: "POST",
                headers: { "RequestVerificationToken": getAntiForgeryToken() },

                success: function () {

                    showToast("success", "Ticker deleted.");

                    setTimeout(function () {

                        location.reload();

                    }, 800);

                },

                error: function () {

                    Swal.fire(
                        "Error",
                        "Unable to delete ticker.",
                        "error"
                    );

                }

            });

        });

    });

}

function wireActivateDeactivate() {

    function getAntiForgeryToken() {
        return $("input[name='__RequestVerificationToken']").first().val() || "";
    }

    $(document).on("click", ".activateBtn", function () {

        let id = $(this).data("id");

        let activate = $(this).text().trim() === "Activate";

        let url = activate
            ? "/Admin/BreakingNews/Activate/"
            : "/Admin/BreakingNews/Deactivate/";

        $.ajax({

            url: url + id,
            type: "POST",
            headers: { "RequestVerificationToken": getAntiForgeryToken() },

            success: function () {

                showToast("success", "Ticker updated.");

                setTimeout(function () {

                    location.reload();

                }, 500);

            },

            error: function () {

                Swal.fire(
                    "Error",
                    "Unable to update ticker.",
                    "error"
                );

            }

        });

    });

}

function wireBulkDelete() {
    const form = document.getElementById("bulkDeleteForm");
    const selectAll = document.getElementById("selectAllBreakingNews");
    const button = document.getElementById("bulkDeleteButton");
    const countLabel = document.getElementById("selectedTickerCount");

    if (!form || !selectAll || !button || !countLabel)
        return;

    const rowSelections = () => Array.from(document.querySelectorAll(".breaking-news-select"));
    const updateSelection = () => {
        const rows = rowSelections();
        const selectedCount = rows.filter(item => item.checked).length;
        button.disabled = selectedCount === 0;
        countLabel.textContent = selectedCount === 0
            ? "No tickers selected"
            : `${selectedCount} ticker(s) selected`;
        selectAll.checked = rows.length > 0 && selectedCount === rows.length;
        selectAll.indeterminate = selectedCount > 0 && selectedCount < rows.length;
    };

    selectAll.addEventListener("change", () => {
        rowSelections().forEach(item => { item.checked = selectAll.checked; });
        updateSelection();
    });
    document.addEventListener("change", event => {
        if (event.target.matches(".breaking-news-select"))
            updateSelection();
    });
    document.addEventListener("click", event => {
        if (event.target.matches(".breaking-news-select"))
            updateSelection();
    });
    form.addEventListener("submit", event => {
        const selectedCount = rowSelections().filter(item => item.checked).length;
        if (selectedCount === 0) {
            event.preventDefault();
            return;
        }

        event.preventDefault();
        Swal.fire({
            title: `Delete ${selectedCount} selected ticker(s)?`,
            text: "The selected tickers will be removed from the public ticker.",
            icon: "warning",
            showCancelButton: true,
            confirmButtonColor: "#dc3545",
            confirmButtonText: "Delete selected"
        }).then(result => {
            if (result.isConfirmed)
                HTMLFormElement.prototype.submit.call(form);
        });
    });

    updateSelection();
}

function wireFilters() {

    $("#searchBox").on("keyup", function () {

        $("#breakingNewsTable")
            .DataTable()
            .search($(this).val())
            .draw();

    });

    $("#statusFilter").on("change", function () {

        $("#breakingNewsTable")
            .DataTable()
            .column(3)
            .search($(this).val())
            .draw();

    });

    $("#styleFilter").on("change", function () {

        $("#breakingNewsTable")
            .DataTable()
            .column(2)
            .search($(this).val())
            .draw();

    });

}

function showToast(icon, title) {

    Swal.fire({

        toast: true,
        position: "top-end",
        icon: icon,
        title: title,
        timer: 2000,
        showConfirmButton: false

    });

}
