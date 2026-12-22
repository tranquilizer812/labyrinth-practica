using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Explorer;
class TestForm:MainForm { public void Press(Keys key) { Message m=new Message();base.ProcessCmdKey(ref m,key); } }
class UiTests {
 static int count;static void Check(bool ok,string name){if(!ok)throw new Exception(name);count++;Console.WriteLine("PASS "+name);}
 [STAThread] static void Main() { Application.EnableVisualStyles();using(var f=new TestForm()) {f.Show();f.Start(new Game(15,42));Application.DoEvents();Check(f.Board.Width>500 && f.Board.Height>500,"board_layout");int p=f.Game.Position;f.Press(Keys.Down);Check(f.Game.Position==p+15,"keyboard_down");f.Press(Keys.P);p=f.Game.Position;f.Press(Keys.Up);Check(f.Game.Paused && f.Game.Position==p,"pause_keyboard");f.Press(Keys.P);f.Press(Keys.W);Check(f.Game.Position==p-15,"resume_and_wasd");f.Press(Keys.H);Check(f.Board.ShowHint,"hint_keyboard");f.ClientSize=new Size(960,720);Application.DoEvents();Check(f.Board.Width>500 && f.Board.Height>500,"minimum_size_layout");f.Start(new Game(31,42));Check(f.Game.Size==31 && !f.Board.ShowHint,"new_game_resets_hint");f.Game.Moves=0;}Console.WriteLine("TOTAL: "+count+" passed, 0 failed"); }
}
