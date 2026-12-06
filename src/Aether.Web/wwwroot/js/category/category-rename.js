export function openRenameModal(categoryId) {

    const modal = document.getElementById("rename-category-modal");
    const input = document.getElementById("rename-category-input");

    if (!modal || !input) {
        return;
    }

    // Remember which category we're renaming.
    modal.dataset.categoryId = categoryId;

    // Display the modal.
    modal.hidden = false;

    // Focus the input so the user can start typing.
    input.focus();
}