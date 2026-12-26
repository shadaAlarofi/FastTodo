#!/usr/bin/env python3
"""
FastTodo - SE341 maintenance tests (black box, over HTTP).

The SAME script is run against the original and the maintained version, so the
two result columns are directly comparable. Only the Python standard library is used.

  python maintenance_tests.py --url http://localhost:5053 \
         --admin-email admin@fasttodo.local --admin-password "<your admin password>"

Optional: --sqlite <file>  lets the script read the database for the two storage checks
          --json <file>    writes the results as JSON
WARNING: run it on a test database only. It creates and deletes users and tasks.
"""
import argparse, datetime, hashlib, base64, html, http.cookiejar, json, re, sqlite3, sys, time
import urllib.error, urllib.parse, urllib.request

ap = argparse.ArgumentParser()
ap.add_argument("--url", default="http://localhost:5053")
ap.add_argument("--admin-email", required=True)
ap.add_argument("--admin-password", required=True)
ap.add_argument("--sqlite")
ap.add_argument("--json")
args = ap.parse_args()
BASE = args.url.rstrip("/")
RUN = str(int(time.time()))[-6:]
PW = "Str0ng-Pass!" + RUN
TODAY = datetime.date.today()
NEXT_WEEK = (TODAY + datetime.timedelta(days=7)).isoformat()
YESTERDAY = (TODAY - datetime.timedelta(days=1)).isoformat()


class Resp:
    def __init__(self, code, body, url, headers):
        self.code, self.raw, self.url, self.headers = code, body, url, headers
        self.text = html.unescape(body.decode("utf-8", "replace"))


class Client:
    """A browser-like session: keeps cookies and follows redirects."""

    def __init__(self):
        self.jar = http.cookiejar.CookieJar(
            policy=http.cookiejar.DefaultCookiePolicy(allowed_domains=None))
        self.op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar))

    def _open(self, req):
        try:
            r = self.op.open(req, timeout=20)
        except urllib.error.HTTPError as e:
            r = e
        return Resp(r.getcode(), r.read(), r.geturl(), dict(r.headers))

    def get(self, path):
        return self._open(urllib.request.Request(BASE + path))

    def post(self, path, data=None, token_from=None, token=True):
        """token_from: page whose anti-forgery token is sent. token=False sends none (a forged request)."""
        data = dict(data or {})
        if token:
            page = self.get(token_from or path).text
            m = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', page)
            if m:
                data["__RequestVerificationToken"] = m.group(1)
        body = urllib.parse.urlencode(data).encode()
        return self._open(urllib.request.Request(BASE + path, data=body, method="POST"))

    # ---- helpers ----
    def register(self, name, email, pw=PW):
        return self.post("/Home/Register", {"UserName": name, "Email": email, "Password": pw, "ConfirmPassword": pw})

    def login(self, email, pw):
        return self.post("/Home/Login", {"Email": email, "Password": pw})

    def add_task(self, title, category="General", desc="demo", due=NEXT_WEEK, prio="1"):
        return self.post("/User/Create", {"Title": title, "Description": desc, "categoryName": category,
                                          "Priority": prio, "DueDate": due}, token_from="/User/Create")

    def task_id(self, title):
        for tid in dict.fromkeys(re.findall(r"/User/Details/(\d+)", self.get("/User/Index").text)):
            if title in self.get(f"/User/Details/{tid}").text:
                return tid
        return None


results = []


def check(code, group, name, fn):
    try:
        ok, note = fn()
    except Exception as e:                       # a crash of the check itself counts as a failure
        ok, note = False, f"{type(e).__name__}: {e}"
    if ok is not None:
        ok = bool(ok)
    results.append({"id": code, "group": group, "name": name, "ok": ok, "note": note})
    print(f"{'SKIP' if ok is None else 'PASS' if ok else 'FAIL'}  {code}  {name}  [{note}]")


def status_of(client, task_id):
    """Selected value of the Status list on the edit page: 0 pending, 1 completed, 2 archived."""
    page = client.get(f"/User/Edit/{task_id}").text
    box = re.search(r'<select[^>]*name="Status".*?</select>', page, re.S).group(0)
    opt = next(o for o in re.findall(r"<option[^>]*>", box) if "selected" in o)
    return re.search(r'value="(\d+)"', opt).group(1)


def edit_data(title, status="0", desc="demo", due=NEXT_WEEK):
    return {"Title": title, "Description": desc, "Status": status, "Priority": "1", "DueDate": due,
            "categoryName": "General"}


def users_in_db(col, email):
    if not args.sqlite:
        return None
    with sqlite3.connect(args.sqlite) as c:
        row = c.execute(f"select {col} from Users where lower(Email)=?", (email.lower(),)).fetchone()
        return row[0] if row else None


# ------------------------------------------------------------------ fixtures
alice, bob, admin = Client(), Client(), Client()
A, B = f"alice{RUN}@test.ly", f"bob{RUN}@test.ly"
alice.register("Alice", A)
bob.register("Bob", B)
admin.login(args.admin_email, args.admin_password)
SECRET = f"AliceSecret{RUN}"
alice.add_task(SECRET)
tid = alice.task_id(SECRET)
assert tid, "fixture failed: Alice's task was not created"


def alice_has(title):
    return title in alice.get(f"/User/Details/{tid}").text


# ------------------------------------------------------------------ regression: what already worked must keep working
carol = Client()
C = f"carol{RUN}@test.ly"


def g_register():
    r = carol.register("Carol", C)
    return "/User" in r.url, "account created and signed in"


def g_login():
    r = Client().login(C, PW)
    return "/User" in r.url, "lands on My Tasks"


def g_wrong_pw():
    c = Client(); c.login(C, "wrong-password")
    return "/Home/Login" in c.get("/User/Index").url, "refused"


def g_create():
    carol.add_task(f"Own{RUN}", category="Work")
    ok = carol.task_id(f"Own{RUN}") is not None and "Work" in carol.get("/Category/Index").text
    return ok, "task and its category saved"


def g_edit():
    t = carol.task_id(f"Own{RUN}")
    carol.post(f"/User/Edit/{t}", edit_data(f"Own{RUN}-v2"))
    return f"Own{RUN}-v2" in carol.get(f"/User/Details/{t}").text, "saved"


def g_done_page():
    t = carol.task_id(f"Own{RUN}-v2")
    carol.post(f"/User/Edit/{t}", edit_data(f"Own{RUN}-v2", status="1"))
    ok = f"Own{RUN}-v2" in carol.get("/User/Completed").text and f"Own{RUN}-v2" not in carol.get("/User/Pending").text
    return ok, "old links still answer"


def g_delete():
    t = carol.task_id(f"Own{RUN}-v2")
    carol.post(f"/User/Delete/{t}")
    return carol.get(f"/User/Details/{t}").code == 404, "deleted"


def g_admin_block():
    return "AccessDenied" in carol.get("/Admin/Dashboard").url, "user is sent to Access Denied"


def g_admin_edit():
    carol.add_task(f"Adm{RUN}")
    t = carol.task_id(f"Adm{RUN}")
    admin.post(f"/Admin/EditTask/{t}", edit_data(f"Adm{RUN}-fixed"))
    ok = f"Adm{RUN}-fixed" in carol.get(f"/User/Details/{t}").text
    admin.post(f"/Admin/DeleteTask/{t}")
    return ok and carol.get(f"/User/Details/{t}").code == 404, "edit and delete"


def g_admin_delete_user():
    u = next((u for u in dict.fromkeys(re.findall(r"/Admin/UserDetails/(\d+)", admin.get("/Admin/Users").text))
              if C in admin.get(f"/Admin/UserDetails/{u}").text), None)
    if not u:
        return False, "user not listed"
    carol.add_task(f"Gone{RUN}")
    admin.post(f"/Admin/DeleteUser/{u}")
    return C not in admin.get("/Admin/Users").text, "user and tasks removed"


check("G01", "regression", "Register", g_register)
check("G02", "regression", "Login", g_login)
check("G03", "regression", "Wrong password is refused", g_wrong_pw)
check("G04", "regression", "Create task with a new category", g_create)
check("G05", "regression", "Edit own task", g_edit)
check("G06", "regression", "Completed / Pending pages", g_done_page)
check("G07", "regression", "Delete own task", g_delete)
check("G08", "regression", "User cannot open admin pages", g_admin_block)
check("G09", "regression", "Admin edits and deletes a task", g_admin_edit)
check("G10", "regression", "Admin deletes a user with tasks", g_admin_delete_user)


# ------------------------------------------------------------------ security
def t_leaked():
    bad = []
    for e, p in (("shada@admin.com", "123456"), ("monya@gmail.com", "7777")):
        c = Client(); c.login(e, p)
        if "/Admin/Dashboard" in c.get("/Admin/Dashboard").url:
            bad.append(e)
    return not bad, "admin login works for: " + ", ".join(bad) if bad else "published passwords rejected"


def t_idor_read():
    r = bob.get(f"/User/Details/{tid}")
    return SECRET not in r.text, f"Bob gets HTTP {r.code}" + (" with Alice's task" if SECRET in r.text else "")


def t_idor_edit():
    bob.post(f"/User/Edit/{tid}", edit_data(f"HackedByBob{RUN}"), token_from="/User/Create")
    ok = alice_has(SECRET)
    if not ok:                                    # restore for the next checks
        alice.post(f"/User/Edit/{tid}", edit_data(SECRET))
    return ok, "title unchanged" if ok else "Bob changed Alice's title"


def t_idor_delete():
    alice.add_task(f"Victim{RUN}")
    v = alice.task_id(f"Victim{RUN}")
    bob.post(f"/User/Delete/{v}", token_from="/User/Create")
    ok = f"Victim{RUN}" in alice.get(f"/User/Details/{v}").text
    return ok, "task still there" if ok else "Bob deleted Alice's task"


def t_get_status():
    alice.get(f"/User/ChangeStatus/{tid}?status=Completed")
    done = status_of(alice, tid) == "1"
    if done:
        alice.post(f"/User/Edit/{tid}", edit_data(SECRET))
    return not done, "a GET link changed the task" if done else "GET has no effect"


def t_csrf_edit():
    r = alice.post(f"/User/Edit/{tid}", edit_data(f"Forged{RUN}"), token=False)
    ok = alice_has(SECRET)
    if not ok:
        alice.post(f"/User/Edit/{tid}", edit_data(SECRET))
    return ok, f"HTTP {r.code}" + ("" if ok else ", forged edit accepted")


def t_csrf_admin():
    c = Client(); mail = f"victim{RUN}@test.ly"; c.register("Victim", mail)
    m = [u for u in dict.fromkeys(re.findall(r"/Admin/UserDetails/(\d+)", admin.get("/Admin/Users").text))
         if mail in admin.get(f"/Admin/UserDetails/{u}").text]
    if not m:
        return False, "user not found in admin list"
    r = admin.post(f"/Admin/DeleteUser/{m[0]}", token=False)
    ok = mail in admin.get(f"/Admin/UserDetails/{m[0]}").text
    return ok, f"HTTP {r.code}" + ("" if ok else ", forged request deleted the user")


def t_salt():
    c = Client(); m = f"twin{RUN}@test.ly"; c.register("Twin", m)
    h1, h2 = users_in_db("PasswordHash", A), users_in_db("PasswordHash", m)
    if h1 is None:
        return None, "skipped: needs --sqlite"
    sha = base64.b64encode(hashlib.sha256(PW.encode()).digest()).decode()
    ok = h1 != h2 and sha not in (h1, h2)
    return ok, "different salted hashes" if ok else "identical unsalted SHA-256 hashes"


def t_weak():
    c = Client(); c.register("Weak", f"weak{RUN}@test.ly", "1")
    ok = "/Home/Login" in c.get("/User/Index").url
    return ok, "rejected" if ok else "account created with password '1'"


def t_bad_email():
    c = Client(); c.register("NoMail", f"not-an-email-{RUN}")
    ok = "/Home/Login" in c.get("/User/Index").url
    return ok, "rejected" if ok else "account created with an invalid e-mail"


def t_unique():
    if not args.sqlite:
        return None, "skipped: needs --sqlite"
    with sqlite3.connect(args.sqlite) as c:
        ok = any(r[2] == 1 and "Email" in [x[2] for x in c.execute(f"pragma index_info('{r[1]}')")]
                 for r in c.execute("pragma index_list('Users')"))
    return ok, "UNIQUE index on Users.Email" if ok else "no UNIQUE index in the database"


def t_logout_get():
    c = Client(); c.login(B, PW); c.get("/Home/Logout")
    ok = "/Home/Login" not in c.get("/User/Index").url
    return ok, "GET does not end the session" if ok else "any link/image can log the user out"


check("S01", "security", "Published admin passwords do not work", t_leaked)
check("S02", "security", "A user cannot READ another user's task", t_idor_read)
check("S03", "security", "A user cannot EDIT another user's task", t_idor_edit)
check("S04", "security", "A user cannot DELETE another user's task", t_idor_delete)
check("S05", "security", "A GET link cannot change task status", t_get_status)
check("S06", "security", "Edit without anti-forgery token is refused", t_csrf_edit)
check("S07", "security", "Admin delete-user without token is refused", t_csrf_admin)
check("S08", "security", "Same password is stored as different hashes", t_salt)
check("S09", "security", "Weak password is refused at registration", t_weak)
check("S10", "security", "Invalid e-mail is refused at registration", t_bad_email)
check("S11", "security", "Database enforces unique e-mail", t_unique)
check("S12", "security", "Logout needs POST", t_logout_get)


# ------------------------------------------------------------------ reliability
def t_empty_login():
    r = Client().post("/Home/Login", {"Email": "x@test.ly", "Password": ""})
    return r.code < 500, f"HTTP {r.code}"


def t_empty_title():
    r = alice.post(f"/User/Edit/{tid}", edit_data(""))
    return r.code < 500, f"HTTP {r.code}"


def t_no_category():
    alice.add_task(f"NoCat{RUN}", category="")
    ok = alice.task_id(f"NoCat{RUN}") is not None
    return ok, "saved" if ok else "rejected although category is optional in the database"


def t_no_desc():
    alice.add_task(f"NoDesc{RUN}", desc="")
    ok = alice.task_id(f"NoDesc{RUN}") is not None
    return ok, "saved" if ok else "rejected"


def t_cat_create():
    r = alice.get("/Category/Create")
    return r.code == 200, f"HTTP {r.code}"


def t_admin_search():
    r = admin.get("/Admin/Users")
    ok = 'users.js' in r.text or 'name="search"' in r.text
    return ok, "search is wired" if ok else "search box exists but its script is never loaded"


def t_404():
    r = alice.get("/User/Details/99999999")
    ok = r.code == 404 and len(r.raw) > 200
    return ok, f"HTTP {r.code}, body {len(r.raw)} bytes"


check("R01", "reliability", "Login with empty password does not crash", t_empty_login)
check("R02", "reliability", "Edit with empty title does not crash", t_empty_title)
check("R03", "reliability", "Task can be created without a category", t_no_category)
check("R04", "reliability", "Task can be created without a description", t_no_desc)
check("R05", "reliability", "Add-category page exists", t_cat_create)
check("R06", "reliability", "Admin user search is functional", t_admin_search)
check("R07", "reliability", "Missing record shows a friendly 404 page", t_404)


# ------------------------------------------------------------------ new functions
def f_search():
    alice.add_task(f"Zebra{RUN}")
    t = alice.get(f"/User/Index?search=Zebra{RUN}").text
    ok = f"Zebra{RUN}" in t and SECRET not in t
    return ok, "only matching tasks listed" if ok else "search parameter ignored"


def f_filter():
    alice.add_task(f"HighPrio{RUN}", prio="2")
    t = alice.get("/User/Index?priority=High").text
    ok = f"HighPrio{RUN}" in t and SECRET not in t
    return ok, "filtered by priority" if ok else "filter ignored"


def f_paging():
    c = Client(); c.register("Pager", f"pager{RUN}@test.ly")
    for i in range(11):
        c.add_task(f"P{i:02d}x{RUN}")
    n1 = len(set(re.findall(rf"P\d\dx{RUN}", c.get("/User/Index").text)))
    n2 = len(set(re.findall(rf"P\d\dx{RUN}", c.get("/User/Index?page=2").text)))
    return (n1, n2) == (9, 2), f"page 1 = {n1} tasks, page 2 = {n2}"


def f_toggle():
    t = alice.task_id(f"Zebra{RUN}")
    alice.post(f"/User/ChangeStatus/{t}", {"status": "Completed"}, token_from="/User/Index")
    ok = status_of(alice, t) == "1"
    btn = "/User/ChangeStatus" in alice.get("/User/Index").text
    return ok and btn, "one-click complete works" if ok and btn else "no control for it in the interface"


def f_overdue():
    alice.add_task(f"Late{RUN}", due=YESTERDAY)
    t = alice.get("/User/Index?overdue=true").text
    ok = f"Late{RUN}" in t and SECRET not in t
    return ok, "overdue view" if ok else "overdue tasks are not marked"


def f_cat_crud():
    n = f"Cat{RUN}"
    alice.post("/Category/Create", {"Name": n, "Description": "d"})
    ids = re.findall(r"/Category/Edit/(\d+)", alice.get("/Category/Index").text)
    cid = next((i for i in ids if n in alice.get(f"/Category/Edit/{i}").text), None)
    if not cid:
        return False, "no edit/delete for categories"
    alice.post(f"/Category/Edit/{cid}", {"Name": n + "B", "Description": "d"})
    renamed = n + "B" in alice.get("/Category/Index").text
    alice.add_task(f"InCat{RUN}", category=n + "B")
    alice.post(f"/Category/Delete/{cid}")
    gone = n + "B" not in alice.get("/Category/Index").text
    kept = alice.task_id(f"InCat{RUN}") is not None
    return renamed and gone and kept, "create, rename, delete; tasks are kept"


def f_cat_idor():
    ids = re.findall(r"/Category/Edit/(\d+)", alice.get("/Category/Index").text)
    if not ids:
        return False, "function not available"
    r = bob.get(f"/Category/Edit/{ids[0]}")
    return r.code == 404, f"Bob gets HTTP {r.code}"


def f_csv():
    alice.add_task(f"=1+1 {RUN}")
    r = alice.get("/User/Export")
    ok = r.code == 200 and r.raw[:3] == b"\xef\xbb\xbf" and SECRET in r.text and f"'=1+1 {RUN}" in r.text
    return ok, "UTF-8 CSV, formulas neutralised" if ok else f"HTTP {r.code}"


def f_arabic():
    c = Client()
    c.post("/Home/SetLanguage", {"lang": "ar", "returnUrl": "/Home/Login"}, token_from="/Home/Login")
    t = c.get("/Home/Login").text
    ok = 'dir="rtl"' in t and "تسجيل الدخول" in t
    return ok, "Arabic interface, RTL" if ok else "English only"


def f_audit():
    r = admin.get("/Admin/AuditLog")
    ok = r.code == 200 and "LoginFailed" in r.text and "Task" in r.text
    return ok, "operations recorded" if ok else f"HTTP {r.code}"


def f_audit_guard():
    r = bob.get("/Admin/AuditLog")
    ok = r.code != 404 and "LoginFailed" not in r.text and "AccessDenied" in r.url
    return ok, "users are sent to Access Denied" if ok else f"HTTP {r.code}"


def f_change_pw():
    c = Client(); m = f"chg{RUN}@test.ly"; c.register("Chg", m)
    new = "New-Pass-99!"
    c.post("/Account/ChangePassword", {"CurrentPassword": PW, "NewPassword": new, "ConfirmPassword": new})
    o, n = Client(), Client(); o.login(m, PW); n.login(m, new)
    ok = "/Home/Login" in o.get("/User/Index").url and "/Home/Login" not in n.get("/User/Index").url
    return ok, "old password stops working" if ok else "function not available"


def f_legacy():
    """An account created by the ORIGINAL version (SHA-256) can still log in, and its hash is upgraded."""
    if not args.sqlite:
        return None, "skipped: needs --sqlite"
    m, old = f"legacy{RUN}@test.ly", "oldpass"
    sha = base64.b64encode(hashlib.sha256(old.encode()).digest()).decode()
    with sqlite3.connect(args.sqlite) as c:
        c.execute("insert into Users(UserName,Email,PasswordHash,CreatedAt) values('Legacy',?,?,'2026-01-01 00:00:00')", (m, sha))
    c2 = Client(); c2.login(m, old)
    ok_login = "/Home/Login" not in c2.get("/User/Index").url
    up = users_in_db("PasswordHash", m) != sha
    return ok_login and up, "old account works, hash upgraded" if up else "hash stays SHA-256"


check("F01", "feature", "Search tasks by text", f_search)
check("F02", "feature", "Filter tasks by priority", f_filter)
check("F03", "feature", "Paging of long lists (9 per page)", f_paging)
check("F04", "feature", "Complete a task with one click", f_toggle)
check("F05", "feature", "Overdue tasks view", f_overdue)
check("F06", "feature", "Category create / rename / delete", f_cat_crud)
check("F07", "feature", "Categories of others are protected", f_cat_idor)
check("F08", "feature", "Export tasks to CSV (Excel, Arabic safe)", f_csv)
check("F09", "feature", "Arabic interface with RTL", f_arabic)
check("F10", "feature", "Audit log for the administrator", f_audit)
check("F11", "feature", "Audit log is hidden from users", f_audit_guard)
check("F12", "feature", "Change password", f_change_pw)
check("F13", "feature", "Old SHA-256 accounts migrate automatically", f_legacy)

ran = [r for r in results if r["ok"] is not None]
passed = sum(r["ok"] for r in ran)
print(f"\n{passed}/{len(ran)} passed, {len(results) - len(ran)} skipped")
if args.json:
    json.dump(results, open(args.json, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
sys.exit(0 if passed == len(ran) else 1)
