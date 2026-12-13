import {randomUUID} from 'node:crypto';
import {email,password} from '../../../../FE_Tenant/e2e/fixtures/workspace.js';
const host="http://127.0.0.1:54622";
let jwt;
async function api(method, path, body) {
 const r=await fetch(host+path,{method,headers:{'Content-Type':'application/json',...(jwt?{Authorization:'Bearer '+jwt}:{})},body:body&&JSON.stringify(body)});
 const text=await r.text();
 if(!r.ok) throw Error(method+' '+path+' => '+r.status+' '+text.slice(0,280));
 const json=text?JSON.parse(text):{};
 return json.value??json;
}
const get=p=>api('GET',p),post=(p,b)=>api('POST',p,b),put=(p,b)=>api('PUT',p,b);
jwt=(await post('/api/v1/auth/login',{email,password})).token;
const key='audit-'+randomUUID().slice(0,8);
await post('/api/v1/platform/tenants',{key,name:'Local QA',applications:['quoting','virtualfit','reelmark'],adminEmail:email});
const v='/t/'+key+'/api/v1/virtualfit', q='/t/'+key+'/api/v1/quoting';
try{
const cfg=await get(v+'/payments/config');
console.log('Initial isDemo',cfg.isDemo);
const config=await put(v+'/payments/config',{...cfg,bankEnabled:false,momoEnabled:true,momoPhone:'0912345678',momoPartnerName:'Local synthetic',expectedRevision:cfg.revision});
const sku=(await get(v+'/products/linen-shirt')).variantSkus.find(s=>s.skuCode==='VF-LIN-WHT-L');
let order=await post(v+'/orders',{checkoutRequestId:randomUUID(),customerName:'Local QA',customerPhone:'0912345678',deliveryMethod:'StorePickup',paymentMethod:'MoMo',items:[{variantSkuId:sku.id,quantity:1}]});
for(const status of ['Confirmed','Packing','Shipping','Delivered']){
 order=await put(v+'/orders/'+order.id+'/status',{status,expectedRevision:order.revision});
 console.log('VirtualFit',order.orderStatus,order.paymentMethod,order.paymentStatus,'isDemo',order.isDemo);
}
}catch(e){console.log(e.message)}
try{
const templates=await get(q+'/templates');
const payload={templateId:templates[0].id,issueDate:new Date(),notes:'v1',items:[{productName:'Test',unit:'Unit',quantity:1,unitPrice:25000}]};
const id=await post(q+'/quotations',payload);
const route=q+'/quotations/'+id;
const a=await get(route), b=await get(route);
console.log('Both read',a.notes,b.notes,a.items[0].unitPrice,b.items[0].unitPrice);
await put(route,{...payload,items:[{...payload.items[0],unitPrice:48000}]});
console.log('Quoting A saved', (await get(route)).items[0].unitPrice);
await put(route,{...payload,notes:'B edits note only'});
const result=await get(route);
console.log('Quoting B saved',result.notes,result.items[0].unitPrice);
}catch(e){console.log(e.message)}
