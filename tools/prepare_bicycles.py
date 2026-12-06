"""Создает seed.sql из исходного ZIP, не изменяя оригинал. Требуется openpyxl."""
from pathlib import Path
import sys,zipfile,io,datetime,calendar,hashlib,base64,json
import openpyxl
root=Path(__file__).resolve().parents[1]
source=Path(sys.argv[1])
log=[]
def q(v):
 return "N'"+str(v).replace("'","''")+"'" if v is not None else 'NULL'
def date(v,order):
 if isinstance(v,datetime.datetime):return v.date().isoformat()
 day,month,year=map(int,str(v).split('.'))
 last=calendar.monthrange(year,month)[1]
 if day>last:
  log.append({'order':order,'field':'OrderedAt','source':str(v),'result':f'{last:02}.{month:02}.{year}','reason':'Несуществующий день заменен последним днем месяца'})
  day=last
 return datetime.date(year,month,day).isoformat()
with zipfile.ZipFile(source) as z:
 def rows(name,header=True):
  data=list(openpyxl.load_workbook(io.BytesIO(z.read('import/'+name)),data_only=True).active.values)
  return [r for r in (data[1:] if header else data) if r[0] is not None]
 users=rows('user_import.xlsx');products=rows('Tovar.xlsx');orders=rows('Заказ_import.xlsx');points=rows('Пункты выдачи_import.xlsx',False)
 for n in z.namelist():
  if n.lower().endswith(('.jpg','.png','.ico')):
   (root/'images/bicycles'/Path(n).name.lower()).write_bytes(z.read(n))
lines=['SET XACT_ABORT ON;','BEGIN TRANSACTION;',"INSERT Roles VALUES (1,N'Авторизированный клиент'),(2,N'Менеджер'),(3,N'Администратор');"]
role={'Авторизированный клиент':1,'Менеджер':2,'Администратор':3}
for u in users:
 salt=hashlib.sha256(('up02-bicycles-'+str(u[2])).encode()).digest()[:16]
 hashed=hashlib.pbkdf2_hmac('sha256',str(u[3]).encode(),salt,100000)
 lines.append('INSERT Users(RoleId,FullName,Login,PasswordHash,PasswordSalt) VALUES ('+','.join([str(role[u[0].strip()]),q(u[1].strip()),q(u[2].strip()),q(base64.b64encode(hashed).decode()),q(base64.b64encode(salt).decode())])+');')
maps={}
for table,col in [('Categories',6),('Manufacturers',5),('Suppliers',4),('Units',2)]:
 values=list(dict.fromkeys(str(p[col]).strip() for p in products));maps[table]={v:i+1 for i,v in enumerate(values)}
 for v in values:lines.append(f'INSERT {table}(Name) VALUES ({q(v)});')
for p in products:
 vals=[q(p[0]),q(p[1]),q(p[9] or ''),str(maps['Categories'][p[6].strip()]),str(maps['Manufacturers'][p[5].strip()]),str(maps['Suppliers'][p[4].strip()]),str(maps['Units'][p[2].strip()]),str(p[3]),str(p[8]),str(p[7]),q(str(p[10]).lower() if p[10] else None)]
 lines.append('INSERT Products(Article,Name,Description,CategoryId,ManufacturerId,SupplierId,UnitId,Price,Quantity,Discount,ImagePath) VALUES ('+','.join(vals)+');')
for p in points:lines.append(f'INSERT PickupPoints(Address) VALUES ({q(p[0])});')
statuses=list(dict.fromkeys(o[7].strip() for o in orders))
for s in statuses:lines.append(f'INSERT OrderStatuses(Name) VALUES ({q(s)});')
userids={u[1].strip():i+1 for i,u in enumerate(users)};productids={p[0]:i+1 for i,p in enumerate(products)}
itemcount=0
for o in orders:
 assert o[5].strip() in userids
 vals=[str(userids[o[5].strip()]),str(o[4]),str(statuses.index(o[7].strip())+1),q(date(o[2],o[0])),q(date(o[3],o[0])),q(o[6])]
 lines.append('INSERT Orders(CustomerId,PickupPointId,StatusId,OrderedAt,DeliveryAt,PickupCode) VALUES ('+','.join(vals)+');')
 parts=[x.strip() for x in o[1].split(',')];assert len(parts)%2==0
 for j in range(0,len(parts),2):
  lines.append(f'INSERT OrderItems VALUES ({o[0]},{productids[parts[j]]},{int(parts[j+1])});');itemcount+=1
lines+=['COMMIT;']
(root/'db/bicycles/seed.sql').write_text('\n'.join(lines)+'\n',encoding='utf-8-sig')
(root/'docs/bicycles/import-log.json').write_text(json.dumps({'counts':{'users':len(users),'products':len(products),'orders':len(orders),'orderItems':itemcount,'pickupPoints':len(points)},'corrections':log},ensure_ascii=False,indent=2),encoding='utf-8')
print('Prepared:',len(products),'products,',len(users),'users,',len(orders),'orders;',len(log),'date correction')
