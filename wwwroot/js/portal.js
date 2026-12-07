(() => {
const token=sessionStorage.getItem("civicToken");
let user={}; try{user=JSON.parse(sessionStorage.getItem("civicUser")||"{}");}catch{}
if(!token){location.replace("/Account/Login");return;}
const role=(user.roles||[]).map(x=>x.toLowerCase())[0]||"";
const $=id=>document.getElementById(id);
const esc=v=>String(v??"").replace(/[&<>"']/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}[c]));
const date=v=>v?new Date(v).toLocaleDateString("en-IN",{day:"2-digit",month:"short",year:"numeric"}):"—";
const statusClass=s=>(s||"").toLowerCase().replace(/[^a-z]/g,"");
const statusPill=s=>`<span class="status-pill ${statusClass(s)}">${esc((s||"").replace(/([A-Z])/g," $1").trim())}</span>`;
const alert=(msg,ok=false)=>{const a=$("portalAlert");a.hidden=false;a.textContent=msg;a.className="portal-alert "+(ok?"success":"error");window.scrollTo({top:0,behavior:"smooth"});};
const hideAlert=()=>{$("portalAlert").hidden=true;};
async function api(url,method="GET",body=null,form=false){
 const opts={method,headers:{"Authorization":`Bearer ${token}`}};
 if(body){if(form)opts.body=body;else{opts.headers["Content-Type"]="application/json";opts.body=JSON.stringify(body);}}
 const res=await fetch(url,opts); const data=await res.json().catch(()=>null);
 if(!res.ok)throw new Error(data?.message||(data?.errors||[]).join(" ")||`Request failed (${res.status})`);
 return data;
}
function navSetup(){
 $("userName").textContent=user.fullName||"CivicTrack member";
 $("userRole").textContent=role.toUpperCase();
 $("userAvatar").textContent=(user.fullName||"C").trim().charAt(0).toUpperCase();
 $("welcomeTitle").textContent=`Welcome, ${(user.fullName||"there").split(" ")[0]}!`;
 $("todayLabel").textContent=new Date().toLocaleDateString("en-IN",{weekday:"long",day:"numeric",month:"long"}).toUpperCase();
 if(role==="citizen"){
   $("welcomeText").textContent="Raise local issues, follow their progress and help make your neighbourhood better.";
   $("navTasks").hidden=true;$("navWorkers").hidden=true;
 }else if(role==="admin"){
   $("welcomeText").textContent="Review incoming civic issues, coordinate your field team and verify completed work.";
   $("navComplaints").querySelector("span").textContent="Manage complaints";
   $("navTasks").hidden=true;
 }else if(role==="worker"){
   $("welcomeText").textContent="Your assigned field work and community impact, all in one place.";
   $("navComplaints").hidden=true;$("navWorkers").hidden=true;
 }else{alert("Unsupported user role.");}
}
function showSection(name){
 document.querySelectorAll(".portal-section").forEach(s=>s.hidden=true);
 const section=$(name+"Section"); if(section)section.hidden=false;
 document.querySelectorAll(".portal-nav button").forEach(b=>b.classList.toggle("active",b.dataset.section===name));
 const titles={overview:"Your neighbourhood, in progress.",complaints:role==="admin"?"Complaint control centre":"Your complaints",tasks:"Assigned field work",workers:"Your field team",notifications:"Your updates"};
 $("pageTitle").textContent=titles[name]||"CivicTrack";
 if(name==="complaints")loadComplaints();
 if(name==="tasks")loadTasks();
 if(name==="workers")loadWorkers();
 if(name==="notifications")loadNotifications();
}
document.querySelectorAll(".portal-nav button").forEach(b=>b.addEventListener("click",()=>showSection(b.dataset.section)));
document.querySelectorAll("[data-open-section]").forEach(b=>b.addEventListener("click",()=>showSection(b.dataset.openSection)));
$("logoutButton").addEventListener("click",()=>{sessionStorage.removeItem("civicToken");sessionStorage.removeItem("civicUser");location.href="/Account/Login";});
$("showComplaintForm")?.addEventListener("click",()=>{$("complaintFormWrap").hidden=false;});
$("closeComplaintForm")?.addEventListener("click",()=>{$("complaintFormWrap").hidden=true;});
$("showWorkerForm")?.addEventListener("click",()=>{$("workerFormWrap").hidden=false;});
$("closeWorkerForm")?.addEventListener("click",()=>{$("workerFormWrap").hidden=true;});
$("closeDetail").addEventListener("click",()=>{$("detailModal").hidden=true;});
$("detailModal").addEventListener("click",e=>{if(e.target===$("detailModal"))$("detailModal").hidden=true;});
$("markAllRead").addEventListener("click",async()=>{try{await api("/api/notifications/read-all","PUT");await loadNotifications();await loadUnread();}catch(e){alert(e.message);}});
function complaintRow(c,admin=false){
 const id=c.complaintId;
 const title=c.title||"Civic issue";
 const category=c.categoryName||c.category||"—";
 const citizen=c.citizenName||c.citizen||"—";
 const assigned=c.assignedWorkerName||c.assignedWorker||"Not assigned";
 let action="";
 if(admin && c.status==="Submitted") action=`<button class="mini-action approve" data-admin-action="approve" data-id="${id}">Approve</button> <button class="mini-action reject" data-admin-action="reject" data-id="${id}">Reject</button>`;
 else if(admin && (c.status==="UnderReview"||c.status==="Reopened")) action=`<button class="mini-action assign" data-admin-action="assign" data-id="${id}">Assign worker</button>`;
 else if(admin && c.status==="PendingVerification") action=`<button class="mini-action verify" data-admin-action="verify" data-id="${id}">Verify proof</button>`;
 return `<tr><td><strong>${esc(c.complaintNumber)}</strong><small>${date(c.createdAt)}</small></td><td><strong>${esc(title)}</strong><small>${esc(category)} · ${esc(c.address||"")}</small></td><td>${esc(citizen)}</td><td>${statusPill(c.status)}</td><td>${admin?esc(assigned):esc(c.priority||"—")}</td><td><button class="table-action" data-detail="${id}">Details</button> ${action}</td></tr>`;
}
function bindDetails(){document.querySelectorAll("[data-detail]").forEach(b=>b.addEventListener("click",()=>showDetails(b.dataset.detail)));}
async function loadOverview(){
 try{
  if(role==="citizen"){
   const data=await api("/api/complaints/my");
   const total=data.length, resolved=data.filter(x=>x.status==="Resolved").length, active=data.filter(x=>!["Resolved","Rejected"].includes(x.status)).length;
   metrics([["▤",total,"Total reports","sage"],["◷",active,"In progress","peach"],["✓",resolved,"Resolved","mint"],["♢",data.filter(x=>x.status==="Submitted").length,"Awaiting review","lavender"]]);
   $("activityTitle").textContent="Your recent complaints";
   $("recentList").innerHTML=data.slice(0,4).map(c=>activityItem(c.title,c.complaintNumber,c.status)).join("")||empty("No complaints yet. Raise your first report.");
   await loadCategories();
  }else if(role==="admin"){
   const [all,pending]=await Promise.all([api("/api/admin/complaints"),api("/api/admin/complaints/pending")]);
   const resolved=all.filter(x=>x.status==="Resolved").length,assigned=all.filter(x=>x.status==="Assigned"||x.status==="InProgress").length,verify=all.filter(x=>x.status==="PendingVerification").length;
   metrics([["▤",all.length,"Total complaints","sage"],["◷",pending.length,"Needs review","peach"],["↗",assigned,"Being handled","mint"],["✓",verify,"Awaiting verification","lavender"]]);
   $("activityTitle").textContent="Latest civic reports";
   $("recentList").innerHTML=all.slice(0,5).map(c=>activityItem(c.title,c.complaintNumber,c.status)).join("")||empty("No complaints received yet.");
   $("complaintsHeading").textContent="Complaint control centre";
  }else if(role==="worker"){
   const tasks=await api("/api/worker/tasks");
   metrics([["▤",tasks.length,"Assigned tasks","sage"],["◷",tasks.filter(x=>x.status==="InProgress").length,"In progress","peach"],["♢",tasks.filter(x=>x.status==="Assigned").length,"To start","lavender"],["✓",tasks.filter(x=>x.status==="PendingVerification").length,"Submitted for review","mint"]]);
   $("activityTitle").textContent="Your latest assignments";
   $("recentList").innerHTML=tasks.slice(0,4).map(c=>activityItem(c.title,c.complaintNumber,c.status)).join("")||empty("No tasks assigned yet.");
  }
 }catch(e){alert(e.message);}
}
function metrics(items){$("metricGrid").innerHTML=items.map(([icon,value,label,color])=>`<div class="metric-card ${color}"><div class="metric-icon">${icon}</div><strong>${value}</strong><span>${label}</span></div>`).join("");}
function activityItem(title,number,status){return `<div class="activity-item"><div class="activity-icon">📍</div><div><strong>${esc(title)}</strong><small>${esc(number)}</small></div>${statusPill(status)}</div>`;}
function empty(msg){return `<div class="empty-state">${esc(msg)}</div>`;}
async function loadCategories(){
 try{const cats=await api("/api/complaints/categories");$("categorySelect").innerHTML='<option value="">Choose category</option>'+cats.map(c=>`<option value="${c.categoryId}">${esc(c.categoryName)}</option>`).join("");}
 catch(e){alert(e.message);}
}
async function loadComplaints(){
 hideAlert();
 try{
  if(role==="citizen"){
   const data=await api("/api/complaints/my");
   $("complaintCount").textContent=`${data.length} reports`;
   $("complaintListTitle").textContent="Complaint register";
   $("complaintList").innerHTML=data.length?`<table class="table civic-table"><thead><tr><th>Reference</th><th>Issue</th><th>Status</th><th>Priority</th><th></th></tr></thead><tbody>${data.map(c=>`<tr><td><strong>${esc(c.complaintNumber)}</strong><small>${date(c.createdAt)}</small></td><td><strong>${esc(c.title)}</strong><small>${esc(c.categoryName)}</small></td><td>${statusPill(c.status)}</td><td>${esc(c.priority)}</td><td><button class="table-action" data-detail="${c.complaintId}">Track →</button></td></tr>`).join("")}</tbody></table>`:empty("No complaints submitted yet. Use the button above to report your first issue.");
  }else if(role==="admin"){
   const data=await api("/api/admin/complaints");
   $("complaintCount").textContent=`${data.length} records`;
   $("complaintListTitle").textContent="All civic complaints";
   $("complaintList").innerHTML=data.length?`<table class="table civic-table"><thead><tr><th>Reference</th><th>Issue</th><th>Citizen</th><th>Status</th><th>Assigned worker</th><th></th></tr></thead><tbody>${data.map(c=>complaintRow(c,true)).join("")}</tbody></table>`:empty("No complaints received.");
   const pending=await api("/api/admin/complaints/pending");
   $("recentList").innerHTML=pending.slice(0,4).map(c=>activityItem(c.title,c.complaintNumber,c.status)).join("")||empty("No pending reviews.");
  }
  bindDetails();
  bindAdminActions();
 }catch(e){alert(e.message);}
}
function bindAdminActions(){
 document.querySelectorAll("[data-admin-action]").forEach(b=>b.addEventListener("click",()=>adminAction(Number(b.dataset.id),b.dataset.adminAction)));
}

// ==========================================
// CUSTOM ADMIN MODALS (NO browser prompt/confirm)
// ==========================================
function addCivicModalStyles() {
 if ($("civicModalStyles")) return;
 const style=document.createElement("style"); style.id="civicModalStyles";
 style.textContent=`
 .civic-modal-overlay{position:fixed;inset:0;z-index:99999;background:rgba(16,47,41,.72);display:flex;align-items:center;justify-content:center;padding:18px;overflow:auto}
 .civic-modal-box{width:100%;max-width:540px;background:#FFFDF7;color:#24352F;border-radius:20px;padding:28px;box-shadow:0 20px 70px rgba(0,0,0,.28)}
 .civic-modal-head{display:flex;justify-content:space-between;gap:15px;margin-bottom:20px}
 .civic-modal-head h2{color:#183F35;margin:7px 0;font-size:24px}
 .civic-modal-head p{color:#718078;margin:0;font-size:13px}
 .civic-modal-close{border:0;border-radius:50%;width:36px;height:36px;background:#E6EEE2;font-size:23px;cursor:pointer}
 .civic-modal-box label{display:block;font-weight:700;font-size:13px;margin:15px 0 7px}
 .civic-modal-box select,.civic-modal-box textarea{width:100%;border:1px solid #d9dfd5;border-radius:10px;padding:12px;background:#fff;color:#24352F}
 .civic-modal-actions{display:flex;justify-content:flex-end;gap:10px;margin-top:22px}
 .civic-modal-actions button{border:0;border-radius:9px;padding:11px 17px;font-weight:700;cursor:pointer}
 .civic-modal-cancel{background:#E6EEE2;color:#183F35}.civic-modal-submit{background:#39866B;color:#fff}.civic-modal-submit.reject{background:#D76B43}
 .resolution-gallery{display:grid;grid-template-columns:repeat(auto-fill,minmax(145px,1fr));gap:12px;margin:12px 0 22px}
 .resolution-photo{display:block;border:1px solid #e2e6dd;border-radius:13px;overflow:hidden;background:#f4f1e8}
 .resolution-photo img{width:100%;height:150px;object-fit:cover;display:block;transition:transform .2s}.resolution-photo:hover img{transform:scale(1.04)}
 .resolution-photo span{display:block;padding:8px 10px;font-size:12px;color:#52645b}
 .proof-section-title{font-weight:800;color:#183F35;margin:20px 0 8px}
 @media(max-width:520px){.civic-modal-box{padding:20px}.civic-modal-actions{flex-direction:column-reverse}.civic-modal-actions button{width:100%}}`;
 document.head.appendChild(style);
}
function civicModal({title,subtitle,content,submitText,submitClass="",readForm}){
 addCivicModalStyles();
 return new Promise(resolve=>{
  const overlay=document.createElement("div");overlay.className="civic-modal-overlay";
  overlay.innerHTML=`<div class="civic-modal-box"><div class="civic-modal-head"><div><span class="eyebrow">CIVICTRACK · ADMIN</span><h2>${esc(title)}</h2><p>${esc(subtitle)}</p></div><button type="button" class="civic-modal-close" data-close>×</button></div><form><div class="civic-modal-fields">${content}</div><div class="civic-modal-actions"><button type="button" class="civic-modal-cancel" data-close>Cancel</button><button type="submit" class="civic-modal-submit ${submitClass}">${esc(submitText)}</button></div></form></div>`;
  document.body.appendChild(overlay);
  const close=value=>{overlay.remove();resolve(value);};
  overlay.querySelectorAll("[data-close]").forEach(b=>b.addEventListener("click",()=>close(null)));
  overlay.addEventListener("click",e=>{if(e.target===overlay)close(null);});
  overlay.querySelector("form").addEventListener("submit",e=>{e.preventDefault();try{close(readForm(overlay));}catch(err){alert(err.message);}});
 });
}
function showReviewModal(action){
 const approved=action==="approve";
 return civicModal({title:approved?"Approve complaint":"Reject complaint",subtitle:approved?"Set the priority and add optional review remarks.":"A reason is required when rejecting a complaint.",submitText:approved?"Approve complaint ✓":"Reject complaint",submitClass:approved?"":"reject",content:`${approved?`<label>Priority</label><select id="civicPriority"><option>Low</option><option selected>Medium</option><option>High</option></select>`:""}<label>${approved?"Review remarks (optional)":"Rejection reason"}</label><textarea id="civicRemarks" rows="4" placeholder="Enter remarks..."></textarea>`,readForm:modal=>{const remarks=modal.querySelector("#civicRemarks").value.trim();if(!approved&&!remarks)throw new Error("Please enter a rejection reason.");return{approved,remarks,priority:approved?modal.querySelector("#civicPriority").value:""};}});
}
function showAssignWorkerModal(workers){
 return civicModal({title:"Assign a field worker",subtitle:"Choose the worker responsible for this complaint.",submitText:"Assign worker →",content:`<label>Select worker</label><select id="civicWorker" required><option value="">Choose worker</option>${workers.map(w=>`<option value="${esc(w.id)}">${esc(w.fullName)} · ${esc(w.email)}</option>`).join("")}</select><label>Assignment instructions (optional)</label><textarea id="civicAssignNotes" rows="3" placeholder="Add work instructions..."></textarea>`,readForm:modal=>{const workerId=modal.querySelector("#civicWorker").value;if(!workerId)throw new Error("Please select a worker.");return{workerId,notes:modal.querySelector("#civicAssignNotes").value.trim()};}});
}
function showVerifyModal(){
 return civicModal({title:"Verify completed work",subtitle:"Review the uploaded resolution photos before deciding.",submitText:"Submit verification",content:`<label>Decision</label><select id="civicVerifyDecision"><option value="true">Approve and mark Resolved</option><option value="false">Reject proof and reopen</option></select><label>Verification remarks (optional)</label><textarea id="civicVerifyRemarks" rows="3" placeholder="Add verification remarks..."></textarea>`,readForm:modal=>({approved:modal.querySelector("#civicVerifyDecision").value==="true",remarks:modal.querySelector("#civicVerifyRemarks").value.trim()})});
}

async function adminAction(id,action){
 try{
  if(action==="approve"||action==="reject"){
   const review=await showReviewModal(action);if(!review)return;
   const result=await api(`/api/admin/complaints/${id}/review`,"POST",review);
   alert(result.message,true);
  }else if(action==="assign"){
   const workers=await api("/api/admin/complaints/workers");
   if(!workers.length){alert("Create a worker account first.");return;}
   const selected=await showAssignWorkerModal(workers);if(!selected)return;
   const result=await api(`/api/admin/complaints/${id}/assign`,"POST",selected);
   alert(result.message,true);
  }else if(action==="verify"){
   const decision=await showVerifyModal();if(!decision)return;
   const result=await api(`/api/admin/complaints/${id}/verify-resolution`,"POST",decision);
   alert(result.message,true);
  }
  await loadComplaints();await loadOverview();await loadUnread();
 }catch(e){alert(e.message);}
}
$("complaintForm")?.addEventListener("submit",async e=>{
 e.preventDefault();const form=e.currentTarget,fd=new FormData(form);
 const files=fd.getAll("images").filter(f=>f&&f.size);fd.delete("images");files.forEach(f=>fd.append("Images",f));
 try{const res=await api("/api/complaints","POST",fd,true);$("complaintFormMessage").textContent=`Submitted! Reference: ${res.complaintNumber}`;$("complaintFormMessage").className="form-message success";form.reset();await loadComplaints();await loadOverview();}
 catch(err){$("complaintFormMessage").textContent=err.message;$("complaintFormMessage").className="form-message error";}
});
async function showDetails(id){
 try{
  let c;
  if(role==="citizen")c=await api(`/api/complaints/${id}`);
  else if(role==="worker")c=await api(`/api/worker/tasks/${id}`);
  else c=await api(`/api/admin/complaints/${id}`);
  let html=`<span class="eyebrow">COMPLAINT DETAILS</span><h2>${esc(c.title)}</h2><p class="detail-ref">${esc(c.complaintNumber||"")}</p><div class="detail-meta">${statusPill(c.status)} <span>${esc(c.categoryName||c.category||"")}</span> <span>${date(c.createdAt)}</span></div><p>${esc(c.description||"")}</p><div class="detail-address">📍 ${esc(c.address||"Address not available")}</div>`;
  if(c.images?.length)html+=`<h3 class="proof-section-title">Citizen complaint photos</h3><div class="resolution-gallery">${c.images.map((src,i)=>`<a class="resolution-photo" href="${esc(src)}" target="_blank" rel="noopener"><img src="${esc(src)}" alt="Complaint photo ${i+1}"><span>Complaint photo ${i+1} · Click to enlarge</span></a>`).join("")}</div>`;
  const resolutionPhotos=c.resolutionImages||c.ResolutionImages||[];
  if(role==="admin"){
   html+=`<h3 class="proof-section-title">Worker resolution proof photos</h3>`;
   if(resolutionPhotos.length){
    html+=`<div class="resolution-gallery">${resolutionPhotos.map((src,i)=>`<a class="resolution-photo" href="${esc(src)}" target="_blank" rel="noopener"><img src="${esc(src)}" alt="Worker resolution proof ${i+1}"><span>Worker proof ${i+1} · Click to view full size</span></a>`).join("")}</div>`;
   }else{
    html+=`<div class="empty-state">Worker has not uploaded resolution proof photos yet.</div>`;
   }
  }
  if(c.history?.length||c.statusHistory?.length){const h=c.history||c.statusHistory;html+=`<h3 class="mt-4">Status timeline</h3><div class="timeline">${h.map(x=>`<div class="timeline-item"><strong>${esc(x.newStatus)}</strong><small>${date(x.changedAt)} · ${esc(x.changedBy||"")}</small><p>${esc(x.remarks||"")}</p></div>`).join("")}</div>`;}
  if(role==="admin")html+=`<div class="admin-detail-actions"><p class="muted">Use the complaint register actions to review, assign workers or verify submitted proof.</p></div>`;
  if(role==="worker"&&(c.status==="Assigned"||c.status==="Reopened"||c.status==="InProgress"))html+=`<div class="worker-update"><h3>Update task</h3><form id="taskUpdateForm" data-id="${id}"><label>Remarks</label><textarea name="remarks" class="form-control civic-input" rows="2"></textarea><label class="mt-2">Resolution proof photos (required when submitting for verification)</label><input type="file" name="proof" class="form-control civic-input" multiple accept=".jpg,.jpeg,.png,.webp"><div class="d-flex gap-2 mt-3"><button class="btn btn-outline-forest" type="button" data-task-status="InProgress">Start work</button><button class="btn btn-coral" type="button" data-task-status="PendingVerification">Submit for verification</button></div></form></div>`;
  $("detailContent").innerHTML=html;$("detailModal").hidden=false;
  document.querySelectorAll("[data-task-status]").forEach(b=>b.addEventListener("click",()=>updateTask(id,b.dataset.taskStatus)));
 }catch(e){alert(e.message);}
}
async function updateTask(id,status){
 const f=$("taskUpdateForm"),fd=new FormData();fd.append("Status",status);fd.append("Remarks",f.elements.remarks.value);
 [...f.elements.proof.files].forEach(file=>fd.append("ResolutionImages",file));
 try{const r=await api(`/api/worker/tasks/${id}/status`,"PUT",fd,true);$("detailModal").hidden=true;alert(r.message,true);await loadTasks();await loadOverview();}
 catch(e){alert(e.message);}
}
async function loadTasks(){
 try{const tasks=await api("/api/worker/tasks");$("taskList").innerHTML=tasks.length?tasks.map(t=>`<article class="task-card"><div class="task-card-top"><span class="eyebrow">${esc(t.complaintNumber)}</span>${statusPill(t.status)}</div><h3>${esc(t.title)}</h3><p>${esc(t.description)}</p><div class="task-info"><span>▦ ${esc(t.category)}</span><span>📍 ${esc(t.address)}</span><span>👤 ${esc(t.citizen)}</span></div><button class="btn btn-coral" data-detail="${t.complaintId}">Open task →</button></article>`).join(""):empty("No tasks assigned to you yet.");bindDetails();}
 catch(e){alert(e.message);}
}
async function loadWorkers(){
 try{
  const workers=await api("/api/admin/complaints/workers");
  $("workerList").innerHTML=workers.length?`<div class="worker-list">${workers.map(w=>`<div class="worker-row"><div class="worker-avatar">${esc(w.fullName.charAt(0).toUpperCase())}</div><div><strong>${esc(w.fullName)}</strong><small>${esc(w.email)} · ${esc(w.phoneNumber||"")}</small></div><span class="worker-active">ACTIVE</span></div>`).join("")}</div>`:empty("No workers created yet.");
 }catch(e){alert(e.message);}
}
$("workerForm")?.addEventListener("submit",async e=>{
 e.preventDefault();const f=Object.fromEntries(new FormData(e.currentTarget).entries());
 try{const r=await api("/api/admin/complaints/workers","POST",f);$("workerFormMessage").textContent=r.message;$("workerFormMessage").className="form-message success";e.currentTarget.reset();await loadWorkers();}
 catch(err){$("workerFormMessage").textContent=err.message;$("workerFormMessage").className="form-message error";}
});
async function loadNotifications(){
 try{const list=await api("/api/notifications");$("notificationList").innerHTML=list.length?list.map(n=>`<div class="notification-item ${n.isRead?"read":""}"><div class="notification-dot">♢</div><div><strong>${esc(n.message)}</strong><small>${date(n.createdAt)}</small></div>${n.isRead?"":`<button class="text-action" data-read="${n.notificationId}">Mark read</button>`}</div>`).join(""):empty("You're all caught up. No notifications yet.");
 document.querySelectorAll("[data-read]").forEach(b=>b.addEventListener("click",async()=>{try{await api(`/api/notifications/${b.dataset.read}/read`,"PUT");await loadNotifications();await loadUnread();}catch(e){alert(e.message);}}));
 }catch(e){alert(e.message);}
}
async function loadUnread(){try{const d=await api("/api/notifications/unread-count");$("notificationBadge").textContent=d.unreadCount;}catch{}}
navSetup();
loadOverview();loadUnread();
// Refresh unread notifications so Admin sees worker verification submissions without manual reload.
setInterval(async()=>{
 await loadUnread();
 const notificationsSection=$("notificationsSection");
 if(notificationsSection && !notificationsSection.hidden) await loadNotifications();
},15000);
document.addEventListener("visibilitychange",()=>{if(!document.hidden){loadUnread();}});
})();
