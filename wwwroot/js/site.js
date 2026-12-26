// يمنع إرسال النموذج مرتين عند الضغط المتكرر على زر الحفظ
document.addEventListener("submit", function (event) {
    const form = event.target;
    if (event.defaultPrevented || form.method !== "post") return;
    if (form.dataset.sent) { event.preventDefault(); return; }
    form.dataset.sent = "1";
});

// عند الرجوع بزر المتصفح تُستعاد الصفحة من الذاكرة، فنسمح بالإرسال من جديد
window.addEventListener("pageshow", function () {
    document.querySelectorAll("form[data-sent]").forEach(f => delete f.dataset.sent);
});
