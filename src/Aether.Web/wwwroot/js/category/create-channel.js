const realmWorkspace = document.querySelector(".realm-workspace");
const modal = document.getElementById("createChannelModal");
const form = modal?.querySelector("form");
const errorMessage = modal?.querySelector("#createChannelError");
const submitButton = form?.querySelector("#createChannelSubmit");

modal?.querySelector("#cancelCreateChannel")?.addEventListener("click", () => {
    modal.close();
});

if (form && errorMessage) {
    form.addEventListener("submit", submitCreateChannel);
}

export function openCreateChannelModal(categoryId) {
    const categoryIdField = form?.elements.namedItem("CategoryId");
    const channelNameField = form?.elements.namedItem("ChannelName");
    const realmId = realmWorkspace?.dataset.realmId;

    if (!modal || !form || !errorMessage || !categoryIdField || !realmId || !categoryId) {
        return;
    }

    form.reset();
    resetValidation();
    clearError();

    categoryIdField.value = categoryId;
    form.action = `/api/realms/${encodeURIComponent(realmId)}/categories/${encodeURIComponent(categoryId)}/channels`;

    if (!modal.open) {
        modal.showModal();
    }

    channelNameField?.focus();
}

async function submitCreateChannel(event) {
    event.preventDefault();
    clearError();

    if (!isFormValid()) {
        return;
    }

    const formData = new FormData(form);
    const channelName = String(formData.get("ChannelName") ?? "").trim();
    const channelType = String(formData.get("ChannelType") ?? "").trim();
    const antiforgeryToken = formData.get("__RequestVerificationToken");

    if (!channelName || !channelType || !antiforgeryToken) {
        showError("The channel details are incomplete. Check them and try again.");
        return;
    }

    if (submitButton) {
        submitButton.disabled = true;
    }

    try {
        const response = await fetch(form.action, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": antiforgeryToken
            },
            body: JSON.stringify({ channelName, channelType })
        });

        if (!response.ok) {
            showError(response.status === 404
                ? "This category is no longer available. Refresh the page and try again."
                : "The channel could not be created. Please try again.");
            return;
        }

        modal.close();

        if (response.redirected) {
            window.location.assign(response.url);
            return;
        }

    } catch {
        showError("We couldn't reach the server. Please try again.");
    } finally {
        if (submitButton) {
            submitButton.disabled = false;
        }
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
    if (!errorMessage) {
        return;
    }

    errorMessage.textContent = "";
    errorMessage.hidden = true;
}

function showError(message) {
    errorMessage.textContent = message;
    errorMessage.hidden = false;
}
