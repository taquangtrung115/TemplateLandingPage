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
await post('/api/v1/platform/tenants',{key,name:'Local QA',applications:['quoting','photoprint','reelmark'],adminEmail:email});
const p='/t/'+key+'/api/v1/photoprint', q='/t/'+key+'/api/v1/quoting';
const prod=await get(p+'/products/in-anh-10x15');
const data={customerName:'Local QA',customerPhone:'0912345678',deliveryMethod:'Pickup',paymentMethod:'Cash',items:[{productId:prod.id,sizeLabel:'10 × 15 cm',widthCm:10,heightCm:15,surfaceName:'Giấy ảnh lụa Fujicolor',turnaroundMode:'Standard',quantity:2,sendAlbumLater:true}]};
const first=await post(p+'/orders',data);
const second=await post(p+'/orders',data);
console.log('PhotoPrint identical checkout, two different codes', first.orderCode!==second.orderCode,first.orderCode,second.orderCode);
const groupId=(await get(q+'/product-groups')).groups[0].id;
const productId=await post(q+'/products',{code:'AUDIT',name:'Local product',unit:'Unit',price:25000,groupId});
const {chromium}=await import('../../../../FE_Tenant/node_modules/playwright/index.mjs');
const {createServer}=await import('../../../../FE_Reelmark/node_modules/vite/dist/node/index.js');
process.env.ONEPORTAL_API_PROXY_TARGET=host;
const server=await createServer({root:process.cwd()+'/FE_Reelmark',server:{host:'127.0.0.1',port:5182,strictPort:true}});
await server.listen();
const browser=await chromium.launch({headless:true});
try{
 for(const width of [1440,390]){
  const page=await browser.newPage({viewport:{width,height:860}});
  page.setDefaultTimeout(60000);
  await page.goto('http://127.0.0.1:5182/t/'+key+'/contact?product='+productId,{waitUntil:'domcontentloaded'});
  await page.locator('#contact-name').fill('Local QA '+width);
  await page.locator('#contact-email').fill('audit'+width+'@example.test');
  await page.locator('#contact-product').selectOption({label:'Local product'});
  await page.locator('#contact-form button[type=submit]').click();
  await page.locator('.contact-status').filter({hasText:'TVS đã nhận'}).waitFor();
  const inquiries=await get('/t/'+key+'/api/v1/reelmark/admin/inquiries?page=1');
  console.log('Reelmark',width,'inquiry saved with matching product',inquiries.items.some(i=>i.name==='Local QA '+width && i.productId===productId));
  await page.close();
 }
}finally{await browser.close();await server.close()}
