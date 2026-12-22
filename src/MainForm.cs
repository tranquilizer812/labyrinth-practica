using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Explorer {
 public class Board:Control {
  public Game Game; public bool ShowHint;
  public Board() { Dock=DockStyle.Fill; DoubleBuffered=true; ResizeRedraw=true; BackColor=Color.FromArgb(16,25,42); }
  protected override void OnPaint(PaintEventArgs e) {
   base.OnPaint(e); if(Game==null) return;
   Graphics g=e.Graphics; int s=Math.Min(Width-40,Height-40)/Game.Size; if(s<1)return;
   int ox=(Width-s*Game.Size)/2,oy=(Height-s*Game.Size)/2;
   using(Brush wall=new SolidBrush(Color.FromArgb(40,56,78)))
   using(Brush floor=new SolidBrush(Color.FromArgb(226,234,240)))
   using(Brush route=new SolidBrush(Color.FromArgb(132,217,207)))
   using(Brush player=new SolidBrush(Color.FromArgb(32,101,224)))
   using(Brush key=new SolidBrush(Color.FromArgb(225,151,21)))
   using(Brush exit=new SolidBrush(Color.FromArgb(40,155,105))) {
    var hint=ShowHint && !Game.Paused ? new System.Collections.Generic.HashSet<int>(Game.Hint()) : new System.Collections.Generic.HashSet<int>();
    for(int i=0;i<Game.Open.Length;i++) { Rectangle r=new Rectangle(ox+i%Game.Size*s,oy+i/Game.Size*s,s,s); g.FillRectangle(Game.Open[i]?floor:wall,r);
     if(hint.Contains(i)) g.FillRectangle(route,r.X+s/3,r.Y+s/3,Math.Max(2,s/3),Math.Max(2,s/3));
     if(i==Game.Exit) { g.FillRectangle(exit,r.X+2,r.Y+2,s-4,s-4); }
     if(Game.Keys.Contains(i) && !Game.Collected.Contains(i)) { g.FillEllipse(key,r.X+s/4,r.Y+s/4,s/2,s/2); }
     if(i==Game.Position) { g.FillEllipse(player,r.X+2,r.Y+2,s-4,s-4); }
    }
   }
   if(Game.Paused || Game.Won) { using(Brush veil=new SolidBrush(Color.FromArgb(225,16,25,42))) g.FillRectangle(veil,ClientRectangle);
    using(Font overlayFont=new Font("Segoe UI",24,FontStyle.Bold)) TextRenderer.DrawText(g,Game.Won?"ЛАБИРИНТ ПРОЙДЕН!":"ПАУЗА",overlayFont,ClientRectangle,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   }
  }
 }
 public class MainForm:Form {
  public Game Game; public Board Board=new Board();
  ComboBox difficulty=new ComboBox(); Label stats=new Label(),status=new Label(); Timer timer=new Timer();
  string savePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ExplorerLabyrinth","save.json");
  public MainForm() {
   Text="Лабиринт исследователя"; ClientSize=new Size(1100,760); MinimumSize=new Size(960,720); StartPosition=FormStartPosition.CenterScreen;
   Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(16,25,42); ForeColor=Color.White; KeyPreview=true;
   var layout=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Padding=new Padding(20) };
   layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,260));
   layout.RowStyles.Add(new RowStyle(SizeType.Absolute,76)); layout.RowStyles.Add(new RowStyle(SizeType.Percent,100)); Controls.Add(layout);
   Label heading=new Label { Text="ЛАБИРИНТ\nИССЛЕДОВАТЕЛЯ",Dock=DockStyle.Fill,Font=new Font("Segoe UI",19,FontStyle.Bold),AutoSize=false }; layout.Controls.Add(heading,0,0);
   layout.Controls.Add(new Label { Text="Соберите 3 ключа\nи найдите зелёный выход",Dock=DockStyle.Fill,ForeColor=Color.LightGray },1,0);
   layout.Controls.Add(Board,0,1);
   var side=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(12,0,0,0) }; layout.Controls.Add(side,1,1);
   side.Controls.Add(new Label {Text="СЛОЖНОСТЬ",Width=230,Height=27,ForeColor=Color.LightGray});
   difficulty.DropDownStyle=ComboBoxStyle.DropDownList; difficulty.Width=230; difficulty.Items.AddRange(new object[]{"Лёгкая · 15 × 15","Средняя · 21 × 21","Сложная · 31 × 31"}); difficulty.SelectedIndex=0; side.Controls.Add(difficulty);
   AddButton(side,"Новая игра",()=>{ if(MessageBox.Show("Начать заново? Несохранённый прогресс будет потерян.",Text,MessageBoxButtons.YesNo)==DialogResult.Yes) Start(new Game(new[]{15,21,31}[difficulty.SelectedIndex],Environment.TickCount)); });
   AddButton(side,"Пауза / продолжить  [P]",TogglePause);
   AddButton(side,"Подсказка маршрута  [H]",()=>{Board.ShowHint=!Board.ShowHint; RefreshState();});
   AddButton(side,"Сохранить",()=>Safe(()=>{Game.Save(savePath); status.Text="Прогресс сохранён.";}));
   AddButton(side,"Загрузить",()=>{if(MessageBox.Show("Заменить текущую игру сохранённой?",Text,MessageBoxButtons.YesNo)==DialogResult.Yes) Safe(()=>{Start(Game.Load(savePath));status.Text="Сохранение загружено.";});});
   stats.Size=new Size(230,85); stats.Margin=new Padding(3,18,3,3); side.Controls.Add(stats);
   side.Controls.Add(new Label {Text="Стрелки / WASD — движение\nСиний круг — персонаж\nЗолотой круг — ключ\nЗелёный квадрат — выход",Size=new Size(230,100),ForeColor=Color.LightGray});
   status.Size=new Size(230,90); status.ForeColor=Color.FromArgb(132,217,207); side.Controls.Add(status);
   timer.Interval=1000; timer.Tick+=(s,e)=>{if(!Game.Paused && !Game.Won) {Game.Seconds++;RefreshState();}}; timer.Start();
   FormClosing+=(s,e)=>{if(!Game.Won && Game.Moves>0 && MessageBox.Show("Выйти? Для сохранения прогресса нажмите «Сохранить» перед выходом.",Text,MessageBoxButtons.YesNo)==DialogResult.No)e.Cancel=true;};
   Start(new Game(15,Environment.TickCount));
  }
  void AddButton(FlowLayoutPanel panel,string title,Action action) {var b=new Button {Text=title,Size=new Size(230,39),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(40,56,78),ForeColor=Color.White,Margin=new Padding(3,8,3,0)};b.Click+=(s,e)=>action();panel.Controls.Add(b);}
  void Safe(Action action) {try {action();}catch(Exception ex) {System.Diagnostics.Trace.WriteLine(ex); MessageBox.Show("Операция не выполнена: "+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);status.Text="Проверьте файл и права доступа.";}}
  public void Start(Game game) {Game=game;Board.Game=game;Board.ShowHint=false;difficulty.SelectedIndex=Array.IndexOf(new[]{15,21,31},game.Size);status.Text="Доберитесь до всех ключей."; RefreshState();}
  void TogglePause() {if(!Game.Won)Game.Paused=!Game.Paused;RefreshState();}
  public void RefreshState() {stats.Text=String.Format("Ключи: {0} / 3\nШаги: {1}\nВремя: {2:D2}:{3:D2}",Game.Collected.Count,Game.Moves,Game.Seconds/60,Game.Seconds%60);Board.Invalidate();}
  protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
   int dx=0,dy=0;
   switch(keyData) {case Keys.Left:case Keys.A:dx=-1;break;case Keys.Right:case Keys.D:dx=1;break;case Keys.Up:case Keys.W:dy=-1;break;case Keys.Down:case Keys.S:dy=1;break;case Keys.P:TogglePause();return true;case Keys.H:Board.ShowHint=!Board.ShowHint;RefreshState();return true;default:return base.ProcessCmdKey(ref msg,keyData);}
   if(Game.Move(dx,dy)) {status.Text=Game.Won?"Победа! Начните новую игру.":(Game.Collected.Count==3?"Все ключи собраны. Идите к выходу.":"Найдите оставшиеся ключи.");RefreshState();} return true;
  }
  protected override void Dispose(bool disposing) {if(disposing)timer.Dispose();base.Dispose(disposing);}
 }
 static class Program {
  [STAThread] static void Main(string[] args) {Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length==2 && args[0]=="--screenshots") {Directory.CreateDirectory(args[1]);using(var form=new MainForm()) {form.Show();form.Start(new Game(15,42));Application.DoEvents();Capture(form,args[1],"01-game.png");form.Board.ShowHint=true;form.RefreshState();Application.DoEvents();Capture(form,args[1],"02-hint.png");form.Game.Paused=true;form.RefreshState();Application.DoEvents();Capture(form,args[1],"03-pause.png");form.Game.Paused=false;foreach(int k in form.Game.Keys)form.Game.Collected.Add(k);form.Game.Position=form.Game.Exit;form.RefreshState();Application.DoEvents();Capture(form,args[1],"04-win.png");}return;}
   Application.Run(new MainForm());
  }
  static void Capture(Form form,string dir,string name) {using(Bitmap bitmap=new Bitmap(form.Width,form.Height)) {form.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(Path.Combine(dir,name),System.Drawing.Imaging.ImageFormat.Png);}}
 }
}
