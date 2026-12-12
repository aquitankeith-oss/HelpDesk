(() => {
const d=JSON.parse(document.getElementById('analytics-data').textContent);
const workload=JSON.parse(document.getElementById('workload-data').textContent).map(r=>({label:r[0],count:Number(r[1])}));
const blue='#0d6efd',green='#198754';
const colors={'New':blue,'In Progress':'#0dcaf0','Awaiting User Response':'#ffc107','Resolved':green,'Closed':'#6c757d','Cancelled':'#212529'};
const base={responsive:true,maintainAspectRatio:false,plugins:{legend:{labels:{boxWidth:24,font:{size:11}}}}};
const groups=[['statusChart',d.statuses],['priorityChart',d.priorities],['categoryChart',d.categories],['workloadChart',workload]];
if(typeof Chart==='undefined'){document.getElementById('analytics-chart-error').hidden=false;return;}
new Chart(document.getElementById('activityChart'),{type:'line',data:{labels:d.labels,datasets:[{label:'Submitted',data:d.submitted,borderColor:blue,backgroundColor:blue,tension:.2,pointRadius:2},{label:'Resolved',data:d.resolved,borderColor:green,backgroundColor:green,tension:.2,pointRadius:2}]},options:{...base,scales:{y:{beginAtZero:true,ticks:{precision:0}},x:{grid:{display:false},ticks:{maxTicksLimit:15}}}}});
new Chart(document.getElementById('statusChart'),{type:'doughnut',data:{labels:d.statuses.length?d.statuses.map(x=>x.label):['No tickets'],datasets:[{data:d.statuses.length?d.statuses.map(x=>x.count):[1],backgroundColor:d.statuses.length?d.statuses.map(x=>colors[x.label]||'#94a3b8'):'#e2e8f0',borderWidth:2}]},options:{...base,cutout:'62%',plugins:{legend:{position:'bottom',labels:{boxWidth:20,font:{size:10}}},tooltip:{enabled:d.statuses.length>0}}}});
for(const [id,rows] of groups.slice(1)){const horizontal=id!=='priorityChart';const canvas=document.getElementById(id);if(horizontal)canvas.parentElement.style.height=Math.max(280,rows.length*23+35)+'px';new Chart(canvas,{type:'bar',data:{labels:rows.map(x=>x.label),datasets:[{data:rows.map(x=>x.count),backgroundColor:id==='categoryChart'?'#fd7e14':blue,borderRadius:3,maxBarThickness:horizontal?16:48}]},options:{...base,indexAxis:horizontal?'y':'x',plugins:{legend:{display:false}},scales:{[horizontal?'x':'y']:{beginAtZero:true,ticks:{precision:0}},[horizontal?'y':'x']:{grid:{display:false},ticks:{autoSkip:false}}}}});}
})();
