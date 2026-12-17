(() => {
    const copyButton = document.querySelector("[data-copy-invite-link]");
    const status = document.querySelector("[data-invite-status]");

    if (!copyButton || !status || !copyButton.dataset.inviteUrl) {
        return;
    }

    copyButton.addEventListener("click", async () => {
        try {
            const inviteUrl = new URL(copyButton.dataset.inviteUrl, window.location.origin);
            await navigator.clipboard.writeText(inviteUrl.href);
            status.textContent = "Invite link copied.";
        } catch {
            status.textContent = "Could not copy the invite link.";
        }
    });
})();
