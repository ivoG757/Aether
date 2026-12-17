(() => {
    const tabBar = document.querySelector("[data-app-tabbar]");
    const realmTabs = tabBar?.querySelector("[data-realm-tabs]");
    const dashboardTab = tabBar?.querySelector("[data-dashboard-tab]");

    if (!tabBar || !realmTabs || !dashboardTab) {
        return;
    }

    const storageKey = "aether.openRealmTabs";
    const currentRealmId = tabBar.dataset.currentRealmId || "";
    let openTabs = readOpenTabs();

    function readOpenTabs() {
        try {
            const storedTabs = JSON.parse(sessionStorage.getItem(storageKey) ?? "[]");
            return Array.isArray(storedTabs) ? storedTabs.filter(isValidTab) : [];
        } catch {
            return [];
        }
    }

    function isValidTab(tab) {
        if (!tab || typeof tab.id !== "string" || typeof tab.name !== "string" || typeof tab.url !== "string") {
            return false;
        }

        try {
            const url = new URL(tab.url, window.location.origin);
            return url.origin === window.location.origin;
        } catch {
            return false;
        }
    }

    function saveOpenTabs() {
        try {
            sessionStorage.setItem(storageKey, JSON.stringify(openTabs));
        } 
        catch {
            // Navigation would still work if browser storage is unavailable
        }
    }

    function rememberRealmTab(tab) {
        const existingIndex = openTabs.findIndex(openTab => openTab.id === tab.id);

        if (existingIndex >= 0) {
            openTabs[existingIndex] = tab;
        } else {
            openTabs.push(tab);
        }

        saveOpenTabs();
        renderTabs();
    }

    function renderTabs() {
        realmTabs.replaceChildren();

        for (const tab of openTabs) {
            const tabItem = document.createElement("span");
            tabItem.className = "app-tab-item";

            const link = document.createElement("a");
            link.className = "app-tab";
            link.href = tab.url;

            const mark = document.createElement("span");
            mark.className = "app-tab-mark";
            mark.setAttribute("aria-hidden", "true");
            mark.textContent = tab.name.substring(0, 1).toUpperCase();

            const label = document.createElement("span");
            label.className = "app-tab-label";
            label.textContent = tab.name;

            link.append(mark, label);

            if (tab.id === currentRealmId) {
                tabItem.classList.add("app-tab-current");
                link.setAttribute("aria-current", "page");
            }

            const closeButton = document.createElement("button");
            closeButton.type = "button";
            closeButton.className = "app-tab-close";
            closeButton.dataset.closeRealmTab = tab.id;
            closeButton.setAttribute("aria-label", `Close ${tab.name} tab`);
            closeButton.textContent = "×";

            tabItem.append(link, closeButton);
            realmTabs.append(tabItem);
        }

        const isDashboardPage = currentRealmId.length === 0;
        dashboardTab.classList.toggle("app-tab-current", isDashboardPage);

        if (isDashboardPage) {
            dashboardTab.setAttribute("aria-current", "page");
        } else {
            dashboardTab.removeAttribute("aria-current");
        }
    }

    if (currentRealmId) {
        const realmName = document.querySelector(".realm-tree h2")?.textContent.trim() || "Realm";
        rememberRealmTab({
            id: currentRealmId,
            name: realmName,
            url: window.location.href
        });
    } else {
        renderTabs();
    }

    document.addEventListener("click", event => {
        const target = event.target instanceof Element ? event.target : null;
        const closeButton = target?.closest("[data-close-realm-tab]");

        if (closeButton) {
            const realmId = closeButton.dataset.closeRealmTab;

            if (!realmId) {
                return;
            }

            openTabs = openTabs.filter(tab => tab.id !== realmId);
            saveOpenTabs();
            renderTabs();

            if (realmId === currentRealmId) {
                window.location.assign(dashboardTab.href);
            }

            return;
        }

        const realmLink = target?.closest("a[data-open-realm-tab]");

        if (!realmLink) {
            return;
        }

        const realmId = realmLink.dataset.realmId;
        const realmName = realmLink.dataset.realmName;

        if (!realmId || !realmName) {
            return;
        }

        rememberRealmTab({
            id: realmId,
            name: realmName,
            url: realmLink.href
        });
    });
})();
