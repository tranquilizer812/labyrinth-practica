using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using Explorer;
class Tests {
 static int count;
 static void Check(bool value,string name) {if(!value)throw new Exception("FAIL: "+name);count++;Console.WriteLine("PASS "+name);}
 static void Walk(Game g,IEnumerable<int> route) {foreach(int p in route.Skip(1).ToArray()) {if(g.Won)break;int dx=p%g.Size-g.Position%g.Size,dy=p/g.Size-g.Position/g.Size;if(!g.Move(dx,dy))throw new Exception("Route blocked");}}
 static bool Reject(Action action) {try{action();return false;}catch{return true;}}
 // Измеряемая исходная версия: копирует полный путь для каждого кандидата.
 static List<int> Legacy(Game g,int target) {
  var queue=new Queue<List<int>>();var seen=new HashSet<int>();queue.Enqueue(new List<int>{g.Position});seen.Add(g.Position);
  while(queue.Count>0) {var path=queue.Dequeue();int p=path[path.Count-1];if(p==target)return path;
   foreach(int n in g.Neighbors(p))if(seen.Add(n)){var next=new List<int>(path);next.Add(n);queue.Enqueue(next);}}
  return new List<int>();
 }
 static void Main(string[] args) {
  string dir=args.Length>0?args[0]:Path.Combine(Path.GetTempPath(),"LabyrinthTests-"+Guid.NewGuid());Directory.CreateDirectory(dir);
  Console.WriteLine("Runtime: "+Environment.Version+"; OS: "+Environment.OSVersion+"; 64 bit: "+Environment.Is64BitProcess);
  foreach(int size in new[]{15,21,31}) {
   bool connected=true,playable=true,borders=true;
   for(int seed=0;seed<100;seed++) {var g=new Game(size,seed);var reachable=new HashSet<int>();var q=new Queue<int>();q.Enqueue(g.Position);reachable.Add(g.Position);while(q.Count>0)foreach(int n in g.Neighbors(q.Dequeue()))if(reachable.Add(n))q.Enqueue(n);
    connected &= reachable.Count==g.Open.Count(x=>x);borders &= Enumerable.Range(0,g.Open.Length).All(i=>!(i%size==0 || i%size==size-1 || i/size==0 || i/size==size-1) || !g.Open[i]);
    foreach(int k in g.Keys.ToArray())Walk(g,g.Route(k));Walk(g,g.Route(g.Exit));playable &= g.Won;
   }
   Check(connected,"connected_100_seeds_size_"+size);Check(borders,"closed_borders_size_"+size);Check(playable,"complete_100_games_size_"+size);
  }
  var game=new Game(15,42);Check(game.Open.SequenceEqual(new Game(15,42).Open),"seed_reproducibility");
  Check(!game.Open.SequenceEqual(new Game(15,43).Open),"different_seed");
  Check(!game.Move(-1,0) && game.Moves==0,"wall_does_not_count_move");
  Check(!game.Move(1,1),"diagonal_rejected");
  game.Paused=true;Check(!game.Move(1,0),"pause_blocks_move");game.Paused=false;
  Walk(game,game.Route(game.Exit));Check(!game.Won,"exit_requires_keys");
  game=new Game(21,77);int key=game.Keys.First();Walk(game,game.Route(key));Check(game.Collected.Contains(key),"key_collected");
  int collected=game.Collected.Count;int nearby=game.Neighbors(game.Position).First(n=>!game.Keys.Contains(n));Walk(game,game.Route(nearby));Walk(game,game.Route(key));Check(game.Collected.Count==collected,"key_not_duplicated");
  Check(game.Hint().Last()!=key,"hint_targets_remaining_key");
  game.Seconds=123;string save=Path.Combine(dir,"test-save.json");game.Save(save);var loaded=Game.Load(save);
  Check(game.Open.SequenceEqual(loaded.Open) && loaded.Position==game.Position && loaded.Moves==game.Moves && loaded.Seconds==123 && loaded.Collected.SetEquals(game.Collected),"save_round_trip");
  game.Seconds=124;game.Save(save);Check(Game.Load(save).Seconds==124 && !File.Exists(save+".tmp"),"atomic_overwrite");
  string valid=File.ReadAllText(save);File.WriteAllText(save,"{bad json");Check(Reject(()=>Game.Load(save)),"malformed_save_rejected");
  File.WriteAllText(save,valid.Replace("\"Version\":1","\"Version\":2"));Check(Reject(()=>Game.Load(save)),"unknown_version_rejected");
  File.WriteAllText(save,valid.Replace("\"Position\":"+game.Position,"\"Position\":0"));Check(Reject(()=>Game.Load(save)),"wall_position_rejected");
  File.WriteAllText(save,new string('x',65537));Check(Reject(()=>Game.Load(save)),"oversize_save_rejected");
  Check(Reject(()=>Game.Load(Path.Combine(dir,"missing.json"))),"missing_save_rejected");
  Check(Reject(()=>new Game(10,1)),"invalid_size_rejected");
  foreach(int k in game.Keys.ToArray())Walk(game,game.Route(k));Walk(game,game.Route(game.Exit));Check(game.Won && !game.Move(-1,0),"victory_locks_movement");
  Check(game.Route(-1).Count==0,"invalid_route_target");
  var large=new Game(31,42);Check(Legacy(large,large.Exit).SequenceEqual(large.Route(large.Exit)),"optimized_route_matches_baseline");
  Console.WriteLine("TOTAL: "+count+" passed, 0 failed");
  for(int i=0;i<100;i++){Legacy(large,large.Exit);large.Route(large.Exit);}
  const int iterations=3000;var oldTimes=new List<double>();var newTimes=new List<double>();
  for(int run=0;run<5;run++){var sw=Stopwatch.StartNew();for(int i=0;i<iterations;i++)Legacy(large,large.Exit);sw.Stop();oldTimes.Add(sw.Elapsed.TotalMilliseconds);sw.Restart();for(int i=0;i<iterations;i++)large.Route(large.Exit);sw.Stop();newTimes.Add(sw.Elapsed.TotalMilliseconds);}
  oldTimes.Sort();newTimes.Sort();Console.WriteLine("BENCHMARK size=31 seed=42 iterations=3000 rounds=5 warmup=100");Console.WriteLine("BASELINE median_ms="+oldTimes[2].ToString("F3",System.Globalization.CultureInfo.InvariantCulture));Console.WriteLine("OPTIMIZED median_ms="+newTimes[2].ToString("F3",System.Globalization.CultureInfo.InvariantCulture));Console.WriteLine("SPEEDUP="+(oldTimes[2]/newTimes[2]).ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
 }
}
