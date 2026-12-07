const AUTH_API = "/api/auth";
function authMessage(target, message, ok=false) {
    target.textContent = message;
    target.className = "form-message " + (ok ? "success" : "error");
}
async function authPost(url, payload) {
    const response = await fetch(url, {
        method: "POST",
        headers: {
            "Content-Type": "application/json"
        },
        body: JSON.stringify(payload)
    });

    const data = await response.json().catch(() => ({
        message: "Unexpected server response."
    }));

    if (!response.ok) {
        let errorMessage = data.message || "Request failed.";

        if (data.errors && data.errors.length > 0) {
            errorMessage += "\n" + data.errors.join("\n");
        }

        throw new Error(errorMessage);
    }

    return data;
}
const loginForm = document.getElementById("loginForm");
if (loginForm) {
    loginForm.addEventListener("submit", async e => {
        e.preventDefault();
        const button = loginForm.querySelector("button[type=submit]");
        const message = document.getElementById("loginMessage");
        const f = new FormData(loginForm);
        button.disabled = true; button.textContent = "Signing in...";
        try {
            const data = await authPost(`${AUTH_API}/login`, {email:f.get("email"), password:f.get("password")});
            sessionStorage.setItem("civicToken", data.token);
            sessionStorage.setItem("civicUser", JSON.stringify({userId:data.userId,fullName:data.fullName,email:data.email,roles:data.roles||[]}));
            const role = (data.roles || []).map(x=>x.toLowerCase());
            if (role.includes("admin") || role.includes("worker") || role.includes("citizen")) location.href="/Portal";
            else throw new Error("Your account does not have a valid CivicTrack role.");
        } catch(err) { authMessage(message, err.message); button.disabled=false; button.textContent="Sign in to CivicTrack ↗"; }
    });
}
const registerForm = document.getElementById("registerForm");
if (registerForm) {
    registerForm.addEventListener("submit", async e => {
        e.preventDefault();
        const button=registerForm.querySelector("button[type=submit]");
        const message=document.getElementById("registerMessage");
        const f=new FormData(registerForm);
        if (f.get("password") !== f.get("confirmPassword")) { authMessage(message,"Passwords do not match."); return; }
        button.disabled=true; button.textContent="Creating account...";
        try {
            await authPost(`${AUTH_API}/register`, Object.fromEntries(f.entries()));
            authMessage(message,"Account created successfully. Redirecting to sign in...",true);
            setTimeout(()=>location.href="/Account/Login",900);
        } catch(err) { authMessage(message,err.message); button.disabled=false; button.textContent="Create citizen account ↗"; }
    });
}
