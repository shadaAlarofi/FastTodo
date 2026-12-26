document.addEventListener("DOMContentLoaded", function () {

    // Smooth input highlight
    const input = document.querySelector("#taskInput");

    if (input) {
        input.addEventListener("focus", () => {
            input.style.borderColor = "#4c4c4c";
        });

        input.addEventListener("blur", () => {
            input.style.borderColor = "#ccc";
        });
    }

});

