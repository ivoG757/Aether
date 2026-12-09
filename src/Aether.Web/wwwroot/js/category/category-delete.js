const realmWorkspace = document.querySelector(".realm-workspace");
const modal = document.getElementById("deleteCategoryModal");
const form = modal?.querySelector("form");
const errorMessage = modal?.querySelector("#deleteCategoryError");
const submitButton = form?.querySelector("#deleteCategorySubmit");
const categoryIdField = form?.elements.namedItem("CategoryId");

modal?.querySelector("#cancelDeleteCategory")?.addEventListener("click", () => {
    modal.close();
});

form?.addEventListener("submit", submitDeleteCategory);

async function submitDeleteCategory(event) {
    event.preventDefault();
    clearError();

    const formData = new FormData(form);
    const realmId = realmWorkspace?.dataset.realmId ?? "";
    const categoryId = String(categoryIdField?.value ?? "");
    const antiforgeryToken = String(
        formData.get("__RequestVerificationToken") ?? ""
    );

    if (!realmId || !categoryId || !antiforgeryToken) {
        showError("The category details are incomplete. Reload the page and try again.");
        return;
    }

    if (submitButton) {
        submitButton.disabled = true;
    }

    try {
        const url = "/api/realms/" + encodeURIComponent(realmId)
            + "/categories/" + encodeURIComponent(categoryId);

        const response = await fetch(url, {
            method: "DELETE",
            headers: {
                "RequestVerificationToken": antiforgeryToken
            }
        });

        if (!response.ok) {
            showError(response.status === 404
                ? "This category may no longer exist, or you may not have permission to delete it."
                : "The category could not be deleted. Please try again.");
            return;
        }

        modal.close();
        window.location.reload();
    } catch (error) {
        console.error("Could not delete the category.", error);
        showError("We couldn't reach the server. Please try again.");
    } finally {
        if (submitButton) {
            submitButton.disabled = false;
        }
    }
}

function clearError() {
    if (!errorMessage) {
        return;
    }

    errorMessage.textContent = "";
    errorMessage.hidden = true;
}

function showError(message) {
    if (!errorMessage) {
        return;
    }

    errorMessage.textContent = message;
    errorMessage.hidden = false;
}

export function openDeleteCategoryModal(categoryId) {
    const realmId = realmWorkspace?.dataset.realmId;

    if (!modal || !form || !categoryIdField || !errorMessage || !realmId || !categoryId) {
        return;
    }

    form.reset();
    clearError();
    categoryIdField.value = categoryId;

    if (!modal.open) {
        modal.showModal();
    }
}