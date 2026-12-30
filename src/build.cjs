const fs=require('fs');
const path=require('path');
const src=__dirname,root=path.dirname(src);
let page=fs.readFileSync(path.join(src,'wall.html'),'utf8').replace('#stage{position:absolute;', '#stage{visibility:hidden;position:absolute;');
page=page.replace(/\/\* @([a-z]+) \*\//g,(_,m)=>fs.readFileSync(path.join(src,m+'.js'),'utf8'));
new Function(page.split('<script>')[1].split('</script>')[0]);
fs.mkdirSync(path.join(root,'outputs'),{recursive:true});
const bytes=fs.readFileSync(path.join(src,'Kali-ASCII-Aligned-3840x2400.png'));
fs.writeFileSync(path.join(root,'outputs','Kali Alive.html'),page.replace('@@IMAGE@@',bytes.toString('base64')));
