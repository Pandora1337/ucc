
window.clickElement = (elementId) => {
    document.getElementById(elementId).click();
};

window.focusElement = (elementId) => {
    document.getElementById(elementId).focus();
};

window.getStorageEstimate = async () => {
    if (!navigator.storage || !navigator.storage.estimate) {
        return null;
    }

    const estimate = await navigator.storage.estimate();
    return estimate;
};

window.downloadFileBytes = async (filename, fileBytes, fileType) => {
    const url = createBlobUrl(fileBytes, fileType);

    const a = document.createElement("a");
    a.href = url;
    a.download = filename;
    a.click();
    a.remove();

    URL.revokeObjectURL(url);
};

window.createBlobUrl = (fileBytes, fileType) => {
    const blob = new Blob([fileBytes], { type: fileType });
    return URL.createObjectURL(blob);
};

window.downloadFileStream = async (filename, streamRef, fileType) => {
    const arrayBuffer = await streamRef.arrayBuffer();
    await downloadFileBytes(filename, arrayBuffer, fileType);
}

window.previewImage = (inputElement, imgElement) => {
    const url = URL.createObjectURL(inputElement.files[0]);
    imgElement.addEventListener('load', () => URL.revokeObjectURL(url), { once: true });
    imgElement.addEventListener('error', () => URL.revokeObjectURL(url), { once: true });
    imgElement.src = url;
};

window.createPopup = async (trigger, tooltip, placement) => {
    const { computePosition, flip, shift } = window.FloatingUIDOM;

    if (!trigger || !tooltip) {
        return;
    }

    computePosition(trigger, tooltip, {
        placement: placement,
        middleware: [
            flip(),
            shift(),
        ]
    }).then(({ x, y }) => {
        Object.assign(tooltip.style, {
            left: `${x}px`,
            top: `${y}px`,
        });
    });
};