const {app,BrowserWindow}=require('electron');
const path=require('node:path');
app.setName('JPGStudios Voice');
function createWindow(){
 const win=new BrowserWindow({width:1280,height:820,minWidth:850,minHeight:600,backgroundColor:'#101827',title:'JPGStudios Voice | JPGStudios Productions LLC',webPreferences:{contextIsolation:true,nodeIntegration:false,sandbox:true}});
 win.webContents.setWindowOpenHandler(()=>({action:'deny'}));
 win.webContents.on('will-navigate',(event)=>event.preventDefault());
 if(process.argv.includes('--dev')) win.loadURL('http://127.0.0.1:5173'); else win.loadFile(path.join(__dirname,'../dist/index.html'));
}
app.whenReady().then(()=>{createWindow();app.on('activate',()=>{if(!BrowserWindow.getAllWindows().length)createWindow()})});
app.on('window-all-closed',()=>{if(process.platform!=='darwin')app.quit()});
