(function () {
    const urlPattern = /^https?:\/\/[^\s]+$/i;

    function validateImageUrlsTextarea(textarea) {
        if (!textarea) return true;

        const lines = textarea.value
            .split(/\r?\n/)
            .map((line) => line.trim())
            .filter((line) => line.length > 0);

        const seen = new Set();
        let message = "";

        for (let i = 0; i < lines.length; i++) {
            const line = lines[i];
            if (!urlPattern.test(line)) {
                message = `Line ${i + 1} must be a valid http:// or https:// URL without spaces.`;
                break;
            }
            const normalized = line.toLowerCase();
            if (seen.has(normalized)) {
                message = `Duplicate image URL on line ${i + 1}: "${line}".`;
                break;
            }
            seen.add(normalized);
        }

        let feedback = textarea.parentElement.querySelector(".js-image-urls-error");
        if (!feedback) {
            feedback = document.createElement("div");
            feedback.className = "text-danger small mt-1 js-image-urls-error";
            textarea.insertAdjacentElement("afterend", feedback);
        }

        feedback.textContent = message;
        textarea.classList.toggle("is-invalid", message.length > 0);
        return message.length === 0;
    }

    document.addEventListener("DOMContentLoaded", function () {
        const textareas = document.querySelectorAll('textarea[name="ImageUrlsText"]');
        textareas.forEach((textarea) => {
            textarea.addEventListener("input", () => validateImageUrlsTextarea(textarea));
            textarea.addEventListener("blur", () => validateImageUrlsTextarea(textarea));

            const form = textarea.closest("form");
            if (form) {
                form.addEventListener("submit", function (e) {
                    const isValid = validateImageUrlsTextarea(textarea);
                    if (!isValid) {
                        e.preventDefault();
                        textarea.focus();
                    }
                });
            }
        });
    });
})();