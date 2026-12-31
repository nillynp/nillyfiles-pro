using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using NillyShellAI;
using NillyHub;

namespace NillyFilesPro
{
    internal sealed class FilesProfile : IDisposable
    {
        private readonly FileStream _lease;
        private readonly string _owner="";
        private bool _unreadable;
        internal bool ReloadProfile { get; private set; }

        internal void EndSession(){ReloadProfile=true;}
        internal bool Member {
            get {
                if(_owner=="" || _lease==null || !AccountScope.CanPersist || _owner!=AccountScope.Key) return false;
                string current;
                return HubIdentity.Load(out current)!="" && current==_owner;
            }
        }
        private string ThemePath {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NillyHub","profiles",_owner,"suite.theme"); }
        }
        internal void ChangeTheme(){
            Options.DarkTheme=!Options.DarkTheme;
            if(!Member) return;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(ThemePath));
                WriteAtomic(ThemePath,Encoding.ASCII.GetBytes(Options.DarkTheme ? "dark" : "light"));
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        private static void WriteAtomic(string file, byte[] data) {
            string tmp=Path.Combine(Path.GetDirectoryName(file),Guid.NewGuid().ToString("N")+".tmp");
            try {
                File.WriteAllBytes(tmp,data);
                if(File.Exists(file)) File.Replace(tmp,file,null);
                else File.Move(tmp,file);
            } finally { if(File.Exists(tmp))File.Delete(tmp); }
        }
        private byte[] Entropy(string path) {
            return Encoding.UTF8.GetBytes("NillyFilesPro|"+_owner+"|"+Path.GetFileName(path));
        }
        private void WritePrivate(string path,byte[] plain) {
            try {
                if(!Member)throw new UnauthorizedAccessException();
                WriteAtomic(path, ProtectedData.Protect(plain,Entropy(path),DataProtectionScope.CurrentUser));
            } finally { Array.Clear(plain,0,plain.Length); }
        }
        private byte[] ReadPrivate(string path) {
            if(!Member)throw new UnauthorizedAccessException();
            return ProtectedData.Unprotect(File.ReadAllBytes(path),Entropy(path),DataProtectionScope.CurrentUser);
        }
        internal string SettingsPath {
            get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NillyFilesPro","profiles",_owner,"settings.bin");}
        }
        internal readonly AppSettings Options;
        internal FilesProfile() {
            try{ _lease=AccountScope.Open(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),true); }
            catch(IOException){}catch(UnauthorizedAccessException){}
            if(_lease!=null && AccountScope.CanPersist)_owner=AccountScope.Key;
            if(!Member){_owner="";Options=new AppSettings();return;}
            
            Options=new AppSettings();
            try {
                if(File.Exists(ThemePath)) Options.DarkTheme=File.ReadAllText(ThemePath).Trim()!="light";
                if(!File.Exists(SettingsPath))return;
                byte[] b=ReadPrivate(SettingsPath);
                try{ Options.Read(b); } finally {Array.Clear(b,0,b.Length);}
            }catch(IOException){_unreadable=true;}catch(UnauthorizedAccessException){_unreadable=true;}catch(CryptographicException){_unreadable=true;}
        }
        internal bool SaveSettings(){
            if(!Member || _unreadable)return false;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                WritePrivate(SettingsPath,Options.Encode());
                return true;
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(CryptographicException){}
            return false;
        }
        public void Dispose(){if(_lease!=null)_lease.Dispose();}
        internal void ManageAccount(Form owner) {
            if(Member && !SaveSettings()) {
                MessageBox.Show(owner,"Δεν αποθηκεύτηκαν οι ρυθμίσεις.","NillyFilesPro");
            }
            if(_lease==null) {
                MessageBox.Show(owner,"Ο λογαριασμός δεν είναι διαθέσιμος. Άνοιξε ξανά την εφαρμογή αφού κλείσεις το παράθυρο σύνδεσης της σουίτας.","NillyFilesPro");
                return;
            }
            bool available=false;
            
            try {
                available=AccountScope.Change(_lease,delegate {
                    using(var dialog=new AccountDialog(Options.DarkTheme,1f,HubIdentity.Load(),delegate(string value,string scope){
                        if(value=="")HubIdentity.Forget();else HubIdentity.Remember(value,scope);
                    },HubIdentity.Post)) dialog.ShowDialog(owner);
                    return true;
                });
            } catch(IOException){} catch(UnauthorizedAccessException){}
            string next;
            HubIdentity.Load(out next);
            if(next!=_owner || (next!="" && !Member) ) {
                ReloadProfile=true;

                
                return;
            }
            
            if(!available) MessageBox.Show(owner,"Κλείσε τις άλλες εφαρμογές της σουίτας που χρησιμοποιούν τον λογαριασμό και δοκίμασε ξανά.","NillyFilesPro");
        }
    }
}

