(() => {
    const realmWorkspace = document.querySelector(".realm-workspace");
    const modal = document.getElementById("createCategoryModal");
    const openButton = document.getElementById("openCreateCategory");
    const cancelButton = document.getElementById("cancelCreateCategory");
    const form = modal?.querySelector("form");
    const errorMessage = modal?.querySelector("#createCategoryError");
    const submitButton = form?.querySelector("#createCategorySubmit");

    if (!modal || !openButton || !cancelButton || !form || !errorMessage || !submitButton) {
        return;
    }

    openButton.addEventListener("click", () => {
        form.reset();
        resetValidation();
        clearError();

        if (!modal.open) {
            modal.showModal();
        }

        form.elements.namedItem("CategoryName")?.focus();
    });

    cancelButton.addEventListener("click", () => modal.close());
    form.addEventListener("submit", submitCreateCategory);

    async function submitCreateCategory(event) {
        event.preventDefault();
        clearError();

        if (!isFormValid()) {
            return;
        }

        const realmId = realmWorkspace?.dataset.realmId;
        const formData = new FormData(form);
        const categoryName = String(formData.get("CategoryName") ?? "").trim();
        const antiforgeryToken = formData.get("__RequestVerificationToken");

        if (!realmId || !categoryName || !antiforgeryToken) {
            showError("The category details are incomplete. Check them and try again.");
            return;
        }

        submitButton.disabled = true;

        try {
            const response = await fetch(
                `/api/realms/${encodeURIComponent(realmId)}/categories`,
                {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                        "RequestVerificationToken": antiforgeryToken
                    },
                    body: JSON.stringify({ categoryName })
                }
            );

            if (!response.ok) {
                showError(response.status === 404
                    ? "This realm is no longer available. Refresh the page and try again."
                    : "The category could not be created. Please try again.");
                return;
            }

            modal.close();
            window.location.reload();
        } catch {
            showError("We couldn't reach the server. Please try again.");
        } finally {
            submitButton.disabled = false;
        }
    }

    function isFormValid() {
        return window.jQuery?.fn?.valid
            ? window.jQuery(form).valid()
            : form.reportValidity();
    }

    function resetValidation() {
        const validator = window.jQuery?.(form).data("validator");
        validator?.resetForm();
    }

    function clearError() {
        errorMessage.textContent = "";
        errorMessage.hidden = true;
    }

    function showError(message) {
        errorMessage.textContent = message;
        errorMessage.hidden = false;
    }
})();
