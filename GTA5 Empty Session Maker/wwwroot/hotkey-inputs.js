function handleHotkeyKeydown(event) {
    if (!(event.target instanceof HTMLInputElement)
        || !event.target.classList.contains("hotkey-input")
        || event.key === "Tab") {
        return;
    }
    event.preventDefault();
}
export function initialize() {
    document.addEventListener("keydown", handleHotkeyKeydown, true);
}
export function reset() {
    document.removeEventListener("keydown", handleHotkeyKeydown, true);
}