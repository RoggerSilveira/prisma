// PC de mentira para testar o app do PRISMA!. So escuta em 127.0.0.1. Uso: node pc-falso.js <cert: pc|impostor> <caso>
const http=require('http'),https=require('https'),fs=require('fs');const [,,quem,caso]=process.argv;
const u32=n=>{const b=Buffer.alloc(4);b.writeUInt32LE(n>>>0);return b};
const capa=p=>{const t=Buffer.alloc(8);t.writeBigUInt64LE(BigInt(p.length));return Buffer.concat([Buffer.alloc(32,1),p,t,Buffer.from('PRISMA01')])};
const marca='abcdefabcdefabcdefabcdef';
const item=(nome,dados,tam)=>Buffer.concat([u32(Buffer.byteLength(nome)),Buffer.from(nome),u32(tam===undefined?dados.length:tam),dados]);
let indice=JSON.stringify({versao:1,pacote:marca,jogos:[{id:'jogo-a',nome:'Jogo de teste'},{id:'..\\..\\mau',nome:'id com caminho'}]});
if(caso==='json-quebrado') indice='{"versao":1,"jogos":[';
if(caso==='json-fundo') indice='['.repeat(500000);
const boa=item('jogo-a-capa.jpg',Buffer.from('x'));
const pacotes={
 'normal':[boa],
 'caminho':[boa,item('..\\..\\fora-capa.jpg',Buffer.from('MAU')),item('../../fora-fundo.jpg',Buffer.from('MAU')),item('C:\\fora-logo.png',Buffer.from('MAU'))],
 'nome-exe':[item('Moonlight.exe',Buffer.from('MAU'))],
 'tamanho-mentiroso':[item('jogo-a-capa.jpg',Buffer.from('x'),0xffffffff)],
 'nome-gigante':[Buffer.concat([u32(0xfffffff0),Buffer.from('a')])],
 'cortado':[Buffer.from([9,0])]};
const pacote=Buffer.concat([Buffer.from(marca),...(pacotes[caso]||pacotes.normal)]);
const xml=c=>`<?xml version="1.0" encoding="utf-8"?><root status_code="200">${c}</root>`;
const app=(n,i)=>`<App><IsHdrSupported>0</IsHdrSupported><AppTitle>${n}</AppTitle><ID>${i}</ID></App>`;
function atender(esquema){return (q,r)=>{const x=new URL(q.url,'http://x');console.log(esquema+' '+x.pathname+(x.pathname==='/appasset'?' '+x.searchParams.get('appid'):''));
 if(x.pathname==='/serverinfo') return r.end(caso==='xml-lixo'?'<root status_code="200"><a'.repeat(20000):xml('<hostname>MEU-PC</hostname><appversion>7.1.431.-1</appversion><GfeVersion>3.23.0.74</GfeVersion><uniqueid>0123456789ABCDEF</uniqueid><HttpsPort>48984</HttpsPort><mac>00:00:00:00:00:00</mac><PairStatus>1</PairStatus><currentgame>0</currentgame><state>SUNSHINE_SERVER_FREE</state><ServerCodecModeSupport>3</ServerCodecModeSupport><gputype>x</gputype><GsVersion>7</GsVersion>'));
 if(x.pathname==='/applist') return r.end(xml(app('PRISMA!',1)+app('PRISMA! dados',2)));
 if(x.pathname==='/appasset') return r.end(capa(x.searchParams.get('appid')==='1'?Buffer.from(indice):pacote));
 r.statusCode=404;r.end()}}
http.createServer(atender('http')).listen(48989,'127.0.0.1');
https.createServer({key:fs.readFileSync(__dirname+'/'+quem+'.key'),cert:fs.readFileSync(__dirname+'/'+quem+'.crt')},atender('https')).on('tlsClientError',()=>console.log('https: o app cortou a conexao')).listen(48984,'127.0.0.1');
