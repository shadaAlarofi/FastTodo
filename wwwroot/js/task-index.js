<script>
    document.addEventListener("DOMContentLoaded", () => {
        document.querySelectorAll(".task-card").forEach(card => {
            card.addEventListener("mouseenter", () => {
                card.style.borderColor = "#714b67";
            });
            card.addEventListener("mouseleave", () => {
                card.style.borderColor = "transparent";
            });
        });
    });
</script>
