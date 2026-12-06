export function openDeleteCategoryModal(categoryId) {

    const modal = document.getElementById("delete-category-modal");
    const input = document.getElementById("delete-category-input");

    if (!modal || !input) {
        return;
    }

    // Remember which category we're deleting.
    modal.dataset.categoryId = categoryId;

    // Display the modal.
    modal.hidden = false;

    // Focus the input so the user can start typing.
    input.focus();
}