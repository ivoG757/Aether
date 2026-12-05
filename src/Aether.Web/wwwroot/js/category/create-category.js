(() => {
    const modal = document.getElementById("createCategoryModal");
    const openButton = document.getElementById("openCreateCategory");
    const cancelButton = document.getElementById("cancelCreateCategory");
    const form = document.querySelector("#createCategoryModal form");
    const errorMessage = document.getElementById("createCategoryError");

    const categoryNavItems = document.querySelectorAll(".category-nav-item");

    if (!modal || !openButton || !cancelButton || !form || !errorMessage) {
        return;
    }



    openButton.addEventListener("click", () => {
        modal.showModal();
    });

    cancelButton.addEventListener("click", () => {
        modal.close();
    });

    form.addEventListener("submit", async (event) => {
        event.preventDefault();
        
        errorMessage.textContent = "";
        errorMessage.hidden = true;

        const data = new FormData(form);

        if (!$(form).valid()) {
            return;
        }

        try {
            const response = await fetch(
                `/api/realms/${data.get("RealmId")}/categories`,
                {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json",
                        "RequestVerificationToken":
                            data.get("__RequestVerificationToken")
                    },
                    body: JSON.stringify({
                        categoryName: data.get("CategoryName")
                    })
                }
            );

            if (!response.ok) {
                throw new Error("Category creation request failed.");
            }

            window.location.reload();

        } catch {
            errorMessage.textContent =
                "Something went wrong while creating the category. Please try again.";
            errorMessage.hidden = false;
        }
    });
})();