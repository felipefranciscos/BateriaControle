// Le SOMENTE a bateria do iPhone pela ponte local do "Dispositivos Apple" (127.0.0.1).
// A chave criada pelo "Confiar" fica so na memoria deste processo: nao e impressa, gravada nem enviada para fora.
// Uso: node iphone-bateria.js <serie sem tracos>   ->   "72 1" (porcentagem, carregando) ou "erro ..."
const net=require('net'),tls=require('tls'),crypto=require('crypto');
const pl=o=>'<?xml version="1.0" encoding="UTF-8"?><plist version="1.0"><dict>'+Object.entries(o).map(([k,v])=>`<key>${k}</key>`+(typeof v==='number'?`<integer>${v}</integer>`:`<string>${v}</string>`)).join('')+'</dict></plist>';
const campo=(x,k)=>(x.match(new RegExp(`<key>${k}</key>\\s*<(?:string|data|integer)>([^<]*)<`))||[])[1];
const dados=(x,k)=>{const v=campo(x,k);return v&&Buffer.from(v.replace(/\s/g,''),'base64')};
function ler(s,mux){return new Promise((ok,no)=>{let b=Buffer.alloc(0);const t=setTimeout(()=>no(Error('sem resposta')),5000);
 const f=d=>{b=Buffer.concat([b,d]);if(b.length<4)return;const n=mux?b.readUInt32LE(0):4+b.readUInt32BE(0);if(b.length<n)return;clearTimeout(t);s.off('data',f);ok(b.subarray(mux?16:4,n).toString())};s.on('data',f)})}
function mux(s,o){const x=Buffer.from(pl({ClientVersionString:'widget',ProgName:'widget',...o})),h=Buffer.alloc(16);h.writeUInt32LE(16+x.length,0);h.writeUInt32LE(1,4);h.writeUInt32LE(8,8);h.writeUInt32LE(1,12);const r=ler(s,true);s.write(Buffer.concat([h,x]));return r}
function lock(s,o){const x=Buffer.from(pl({Label:'widget',...o})),h=Buffer.alloc(4);h.writeUInt32BE(x.length,0);const r=ler(s,false);s.write(Buffer.concat([h,x]));return r}
const abre=()=>new Promise((ok,no)=>{const s=net.connect(27015,'127.0.0.1',()=>ok(s));s.once('error',no)});
const fim=(m)=>{process.stdout.write(m+'\n',()=>process.exit())};
(async()=>{
 const alvo=(process.argv[2]||'').toUpperCase();
 let s=await abre();const l=await mux(s,{MessageType:'ListDevices'});s.destroy();
 const a=[...l.matchAll(/<key>Properties<\/key>\s*<dict>([\s\S]*?)<\/dict>/g)].map(m=>m[1]).find(p=>campo(p,'ConnectionType')!=='Network'&&(campo(p,'SerialNumber')||'').replace(/-/g,'').toUpperCase()===alvo);
 if(!a)return fim('erro aparelho ausente na ponte');
 s=await abre();const pr=await mux(s,{MessageType:'ReadPairRecord',PairRecordID:campo(a,'SerialNumber')});s.destroy();
 const bruto=dados(pr,'PairRecordData');if(!bruto)return fim('erro sem autorizacao');
 const r=bruto.toString();
 s=await abre();if(campo(await mux(s,{MessageType:'Connect',DeviceID:+campo(a,'DeviceID'),PortNumber:0x7EF2}),'Number')!=='0')return fim('erro conexao recusada');
 const ss=await lock(s,{Request:'StartSession',HostID:campo(r,'HostID'),SystemBUID:campo(r,'SystemBUID')});
 if(campo(ss,'Error'))return fim('erro sessao '+campo(ss,'Error'));
 const t=tls.connect({socket:s,cert:dados(r,'HostCertificate'),key:dados(r,'HostPrivateKey'),rejectUnauthorized:false,ciphers:'DEFAULT@SECLEVEL=0'});
 await new Promise((ok,no)=>{t.once('secureConnect',ok);t.once('error',no)});
 // O certificado nao tem autoridade publica: aceita apenas o do iPhone que foi autorizado
 const pk=c=>new crypto.X509Certificate(c).publicKey.export({type:'spki',format:'der'});
 if(!pk(t.getPeerCertificate().raw).equals(pk(dados(r,'DeviceCertificate'))))return fim('erro aparelho nao confere');
 const le=k=>lock(t,{Request:'GetValue',Domain:'com.apple.mobile.battery',Key:k});
 const v=await le('BatteryCurrentCapacity'),c=await le('BatteryIsCharging');
 fim(campo(v,'Value')?campo(v,'Value')+' '+(/<key>Value<\/key>\s*<true/.test(c)?1:0):'erro '+campo(v,'Error'));
})().catch(e=>fim('erro '+(e.code||e.message)));
setTimeout(()=>fim('erro tempo esgotado'),12000);
