#!/usr/bin/env python3
"""Walk a LOCAL copy of the forum. usage: smoke.py [--setup|--post] email password [base]"""
import sys,re,html,urllib.request,urllib.parse,urllib.error,http.cookiejar,time
setup="--setup" in sys.argv; post="--post" in sys.argv; a=[x for x in sys.argv[1:] if x[:2]!="--"]
email,pw=a[:2]; B=a[2] if len(a)>2 else "http://127.0.0.1:5010"
assert urllib.parse.urlparse(B).hostname in("127.0.0.1","localhost"),"local only"
op=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
bad=0
def req(path,data=None,xhr=False,quiet=False):
    global bad
    body=urllib.parse.urlencode(data).encode() if data is not None else None
    r=urllib.request.Request(urllib.parse.urljoin(B,path),body,{"X-Requested-With":"XMLHttpRequest"} if xhr else {})
    t0=time.time()
    try: x=op.open(r,timeout=40); code=x.status
    except urllib.error.HTTPError as e: x=e; code=e.code
    t=x.read().decode("utf-8","replace"); ms=int((time.time()-t0)*1000)
    err=code>=400
    if err: bad+=1
    if not quiet or err: print(f"{code} {ms:5}ms {'POST' if data is not None else 'GET '} {path[:70]} -> {x.geturl()[len(B):][:60]}")
    if err: print("     ",html.unescape(re.sub(r"\s+"," ",t))[:420])
    return code,t,x.geturl()
def fields(t):
    f={}
    for m in re.finditer(r"<(?:input|textarea|select)\b[^>]*>",t):
        n=re.search(r'name="([^"]*)"',m[0]); v=re.search(r'value="([^"]*)"',m[0])
        if n and 'type="checkbox"' not in m[0]: f.setdefault(n[1],html.unescape(v[1]) if v else "")
    return f
def submit(page,upd,path=None):
    _,t,u=req(page); f=fields(t); f.update(upd); return req(path or page,f)
if setup:
    submit("/Account/Register",dict(Email=email,Password=pw,DisplayName="Tester",ConfirmThirteen="true"))
else:
    submit("/Account/Login",dict(Email=email,Password=pw,RememberMe="false"))
c,t,u=req("/")
if "/Account/Login" in u: sys.exit("NOT SIGNED IN")
if setup:
    for s in("InstallRoles","InstallCategories","InstallBoards","InstallAdmins"): req("/Administration/"+s,dict(CurrentStep=0,Take=1,LastRecordId=0),True)
    submit("/Account/Login",dict(Email=email,Password=pw,RememberMe="false"))
if setup or post:
    def errs(t): return [html.unescape(x) for x in re.findall(r"<li>([^<]{4,160})</li>",t[t.find("validation-summary"):][:900])] if "validation-summary-errors" in t else []
    bd=re.search(r"/Topics/Index/(\d+)",req("/Boards/Index")[1])[1]
    _,t,u=submit("/Topics/Create/"+bd,{"body":"Hello [b]world[/b]","Selected_"+bd:"True","action":"Save"},"/Topics/Create")
    m=re.search(r"/Topics/Display/(\d+)",u); print("   topic:",m and m[1],errs(t)); bad+=not m
    if m:
        tid=m[1]; time.sleep(4); _,t,_=req("/Topics/Display/"+tid)
        tok=re.search(r'__RequestVerificationToken"[^>]*value="([^"]+)"',t)[1]
        _,t,u=req("/Messages/Reply",{"Id":0,"TopicId":tid,"body":"A reply [i]here[/i]","DisableMerging":"true","__RequestVerificationToken":tok})
        ok="A reply <span class=\"bbc-italic\">here" in t; print("   reply shown:",ok,errs(t)); bad+=not ok
for p in("/Boards/Index","/Boards/Manage","/Topics/Index","/Topics/Index/0/1?unread=1","/Topics/Bookmarks","/Notifications/Index","/Quotes/Index","/Smileys/Index","/Roles/Index","/Account/Index","/Account/Details","/StrippedUrls/Index","/Messages/History","/Home/WhosOnline","/Administration/Maintenance"): req(p)
# follow a sample of links found on list pages
seen=set()
for p in("/Boards/Index","/Topics/Index","/Account/Index"):
    _,t,_=req(p,quiet=True)
    for h in re.findall(r'href="(/(?:Topics/(?:Index|Display|Latest)|Account/Details|Messages/History)[^"#]*)',t):
        h=html.unescape(h)
        if h not in seen and len(seen)<40: seen.add(h); req(h,quiet=True)
print(f"links followed: {len(seen)}; FAILURES: {bad}"); sys.exit(bool(bad))
