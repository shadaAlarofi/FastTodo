document.addEventListener("DOMContentLoaded", () => {
    const inputs = document.querySelectorAll("input, textarea, select");

    inputs.forEach(input => {
        input.addEventListener("focus", () => {
            input.style.transform = "scale(1.01)";
        });

        input.addEventListener("blur", () => {
            input.style.transform = "scale(1)";
        });
    });
});
