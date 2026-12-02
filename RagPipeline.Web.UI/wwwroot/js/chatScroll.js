// Chat Workspace composer + thread auto-scroll helpers.
//
// Both of these need real browser APIs Blazor Server has no equivalent for:
// - Enter-sends / Shift+Enter-newlines in the same <textarea> needs a *conditional*
//   preventDefault (only for plain Enter), which Blazor's @onkeydown:preventDefault
//   can only apply unconditionally to every keydown on the element.
// - Deciding whether to auto-scroll needs the element's live scrollTop/scrollHeight,
//   which Blazor Server has no way to read without a round trip like this one anyway.

const NEAR_BOTTOM_THRESHOLD_PX = 120;

export function initComposer(textareaEl, dotNetRef) {
    if (!textareaEl) {
        return;
    }

    textareaEl.addEventListener('keydown', (e) => {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            dotNetRef.invokeMethodAsync('OnComposerEnterPressed');
        }
    });
}

export function scrollToBottomIfNearEnd(containerEl, force) {
    if (!containerEl) {
        return;
    }

    const distanceFromBottom = containerEl.scrollHeight - containerEl.scrollTop - containerEl.clientHeight;

    if (force || distanceFromBottom < NEAR_BOTTOM_THRESHOLD_PX) {
        containerEl.scrollTop = containerEl.scrollHeight;
    }
}
