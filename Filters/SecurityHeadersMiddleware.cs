namespace FastTodo.Filters
{
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly bool _useCsp;

        public SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment env)
        {
            _next = next;
            // Visual Studio يحقن سكربتات داخلية أثناء التطوير، لذلك تُفعّل CSP خارج بيئة التطوير فقط
            _useCsp = !env.IsDevelopment();
        }

        public Task InvokeAsync(HttpContext context)
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "same-origin";

            if (_useCsp)
                headers["Content-Security-Policy"] =
                    "default-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

            return _next(context);
        }
    }
}
