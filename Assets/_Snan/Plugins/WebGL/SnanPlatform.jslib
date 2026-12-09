mergeInto(LibraryManager.library, {
    Snan_IsMobileBrowser: function () {
        if (typeof navigator === "undefined") {
            return 0;
        }
        var ua = navigator.userAgent || navigator.vendor || (typeof window !== "undefined" ? window.opera : "") || "";
        var isMobileUa = /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini|Mobile|Tablet/i.test(ua);
        var isIpadOs = navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1;
        return (isMobileUa || isIpadOs) ? 1 : 0;
    },

    Snan_GetBrowserLanguage: function () {
        var lang = "en";
        if (typeof navigator !== "undefined") {
            if (navigator.languages && navigator.languages.length > 0 && navigator.languages[0]) {
                lang = navigator.languages[0];
            } else if (navigator.language) {
                lang = navigator.language;
            } else if (navigator.userLanguage) {
                lang = navigator.userLanguage;
            }
        }
        var bufferSize = lengthBytesUTF8(lang) + 1;
        var buffer = _malloc(bufferSize);
        stringToUTF8(lang, buffer, bufferSize);
        return buffer;
    },

    Snan_IsPointerLocked: function () {
        if (typeof document === "undefined") {
            return 0;
        }
        return document.pointerLockElement != null ? 1 : 0;
    }
});
