using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using Glyph=NillyHub.AkIcon;
using Draw=NillyHub.AkDraw;
namespace NillyFilesPro
{
    internal sealed partial class MainForm
    {
        private readonly System.Windows.Forms.Timer _sessionCheck=new System.Windows.Forms.Timer{Interval=3000};
        private void WatchSession(){
            if(_signed&&!Busy&&Enabled&&!IsDisposed&&!Profile.Member){Profile.EndSession();Close();}
        }
        private bool _dark { get{return _theme.Dark;} }
        private Button _account;
        private Label _logo;
        private Panel _brand;
        private FilesProfile Profile;
        private bool Dark {get{return _dark;}}
        private Color Ink {get{return (_dark ? Color.FromArgb(242,244,249) : Color.FromArgb(32,34,41));}}
        private Color Orange {get{return (_dark ? Color.FromArgb(252,150,31) : Color.FromArgb(165,76,0));}}
        private Color Surface {get{return (_dark ? Color.FromArgb(36,39,47) : Color.White);}}
        private Color Muted {get{return (_dark ? Color.FromArgb(165,175,195) : Color.FromArgb(83,95,115));}}
        internal bool ReloadProfile { get{return Profile.ReloadProfile;} }
        private void BuildSuiteBar() {
            _brand=new Panel{Dock=DockStyle.Top,Height=60,Width=ClientSize.Width};
            _logo=new Label {Text="NillyFiles Pro",Font=new Font("Segoe UI",11.5f,FontStyle.Bold),Bounds=new Rectangle(50,0,153,58),TextAlign=ContentAlignment.MiddleLeft};
            _brand.Controls.Add(_logo);
            var logo=NillyHub.IconLoader.LoadEmbeddedResourceIcon("NillyFilesPro.ico",22);
            if(logo==null && Icon!=null)logo=Icon.ToBitmap();
            _brand.Paint+=delegate(object sender,PaintEventArgs e) {
                if(logo!=null)e.Graphics.DrawImage(logo,20,19,22,22);
                
            };
            _brand.Disposed+=delegate {if(logo!=null)logo.Dispose();};
            _account=new Button {Text="",FlatStyle=FlatStyle.Flat,Width=57,Height=42,Cursor=Cursors.Hand,AccessibleName="Λογαριασμός"};
            _account.FlatAppearance.BorderSize=0;
            _account.Paint+=delegate(object sender,PaintEventArgs e){
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                var c=!_signed?Ink:Orange;
                using(var brush=new SolidBrush(Surface))g.FillEllipse(brush,4,5,32,32);
                using(var p=new Pen(!_signed?Muted:c,1f))g.DrawEllipse(p,4,5,32,32);
                Draw.DrawIcon(g,Glyph.Person,20,21,19,c);
                using(var p=new Pen(c,1.5f))g.DrawLines(p,new Point[]{new Point(43,19),new Point(47,23),new Point(51,19)});
            };
            _account.Click+=delegate{ShowAccountMenu();};
            _brand.Controls.Add(_account);
            _topActions.Dock=DockStyle.None;
            _topActions.AutoSize=false;
            _topActions.SetBounds(ClientSize.Width-612,0,490,58);
            _brand.Controls.Add(_topActions);
            _topActions.Anchor=AnchorStyles.Top|AnchorStyles.Right;
            _btnTheme.SetBounds(ClientSize.Width-119,12,37,36);
            _brand.Controls.Add(_btnTheme);_btnTheme.Anchor=AnchorStyles.Top|AnchorStyles.Right;
            _brand.Paint+=delegate(object o,PaintEventArgs e){using(var p=new Pen(Edge))e.Graphics.DrawLine(p,0,59,_brand.Width,59);};
            _account.Location=new Point(ClientSize.Width-72,9);
            _account.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        }
        private ContextMenuStrip AccountMenu() {
            var menu=NillyHub.HubMenuColors.CreateMenu(Dark,new Font("Segoe UI",10f));
            var header=menu.Items.Add(Profile.Member?"Nilly Graphics   ·   Συνδεδεμένος":"Nilly Graphics   ·   Επισκέπτης");
            header.ForeColor=Orange;
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Profile.Member?"Ο λογαριασμός μου":"Σύνδεση / Εγγραφή",null,delegate {BeginInvoke((Action)ManageAccount);});
            menu.Items.Add(Dark?"Φωτεινό θέμα":"Σκούρο θέμα",null,delegate{ToggleTheme();});
            foreach(ToolStripItem item in menu.Items)if(!(item is ToolStripSeparator))item.Padding=new Padding(10,9,10,9);
            return menu;
        }
        private void ShowAccountMenu(){
            var menu=AccountMenu();
            menu.Closed+=delegate {BeginInvoke((Action)delegate{menu.Dispose();});};
            menu.Show(_account,new Point(_account.Width-menu.PreferredSize.Width,_account.Height+4));
        }

        private bool _signed;
        internal bool Busy;
        private void ManageAccount(){
            if(Busy || IsDisposed)return;

            Busy=true;
            try {Profile.ManageAccount(this);}
            finally{Busy=false;}
            if(Profile.ReloadProfile)Close();
        }

        private Color Edge {get{return _dark?Color.FromArgb(52,57,69):Color.FromArgb(208,215,226);}}
        private void SetPalette(){
            _brand.BackColor=_theme.BgPanel;_logo.ForeColor=Ink;_account.ForeColor=Ink;
            _account.Invalidate();_brand.Invalidate();
            _lblCredit.ForeColor=Muted;
            _lblCredit.Text=_signed?"Συνδεδεμένος   ·   Τοπικές ρυθμίσεις":"Επισκέπτης   ·   Προσωρινές ρυθμίσεις";
            _account.AccessibleName=_signed?"Ο λογαριασμός μου":"Σύνδεση ή εγγραφή";
            _btnTheme.AccessibleName=_dark?"Φωτεινό θέμα":"Σκούρο θέμα";
            _btnTheme.Hint=_btnTheme.AccessibleName;
        }
        private void ArrangePanes(){
            if(WindowState==FormWindowState.Minimized||_splitPanes==null||_sidebar==null)return;
            int w=ClientSize.Width;
            _sidebar.Visible=w>=(_settings.DualPane?(_settings.ShowPreview?1310:1060):(_settings.ShowPreview?950:0));
            _previewPanel.Width=w<950?220:268;
            if(_settings.DualPane && _splitPanes.Width>=584){
                _splitPanes.Panel1MinSize=285;
                _splitPanes.Panel2MinSize=285;
                if(_splitPanes.SplitterDistance<=286 || _splitPanes.Panel2.Width<=286)
                    _splitPanes.SplitterDistance=_splitPanes.Width/2;
            }
        }
    }
}
