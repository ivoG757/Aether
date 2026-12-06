import { openRenameModal } from "./category-rename.js";
import { openCreateChannelModal } from "./create-channel.js";
import { openDeleteCategoryModal } from "./category-delete.js";

(() => {
    const categoryList = document.querySelector(".channel-category");
    const menu = document.getElementById("category-menu");

    if (!categoryList || !menu) {
        return;
    }

    let lastCategoryTitle = null;

    function closeMenu(restoreFocus = false) {
        if (menu.hidden) {
            return;
        }

        menu.hidden = true;

        if (restoreFocus && lastCategoryTitle?.isConnected) {
            lastCategoryTitle.focus();
        }

        lastCategoryTitle = null;
    }

    categoryList.addEventListener("contextmenu", event => {
        const target = event.target instanceof Element ? event.target : null;
        const categoryTitle = target?.closest("[data-category-context]");

        if (!categoryTitle) {
            closeMenu();
            return;
        }

        event.preventDefault();

        lastCategoryTitle = categoryTitle;
        menu.dataset.categoryId = categoryTitle.dataset.categoryContext;
        menu.hidden = false;

        const bounds = categoryTitle.getBoundingClientRect();

        const pointerX = event.clientX || bounds.left;
        const pointerY = event.clientY || bounds.bottom;
        const margin = 8;
        const maxLeft = Math.max(margin, window.innerWidth - menu.offsetWidth - margin);
        const maxTop = Math.max(margin, window.innerHeight - menu.offsetHeight - margin);

        menu.style.left = `${Math.max(margin, Math.min(pointerX + 4, maxLeft))}px`;
        menu.style.top = `${Math.max(margin, Math.min(pointerY + 4, maxTop))}px`;

        menu.querySelector("button")?.focus();
    });

    document.addEventListener("pointerdown", event => {
        if (!menu.hidden && !menu.contains(event.target)) {
            closeMenu();
        }
    });

    document.addEventListener("keydown", event => {
        if (event.key === "Escape" && !menu.hidden) {
            event.preventDefault();
            closeMenu(true);
        }
    });

    function handleCategoryAction(categoryId, clickedCategoryOption) {

        switch(clickedCategoryOption) {
            case "openRenameCategory":
                openRenameModal(categoryId);
                break;
            case "openCreateChannel":
                openCreateChannelModal(categoryId);
                break;
            case "openDeleteCategory":
                openDeleteCategoryModal(categoryId);
                break;
        }
    }

    menu.addEventListener("click", event => {

        if (!(event.target instanceof Element)) {
            return;
        }

        const button = event.target.closest("button");

        if (!button) {
            return;
        }

        const categoryId = menu.dataset.categoryId;

        if (!categoryId) {
            return;
        }

        closeMenu();

        handleCategoryAction(categoryId, button.dataset.action);
    });

    categoryList.addEventListener("scroll", () => closeMenu());
    window.addEventListener("resize", () => closeMenu());
})();
