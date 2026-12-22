using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace Explorer {
 [DataContract] public class SaveData {
  [DataMember] public int Version=1;
  [DataMember] public int Size;
  [DataMember] public int Seed;
  [DataMember] public int Position;
  [DataMember] public int Moves;
  [DataMember] public int Seconds;
  [DataMember] public int[] Collected;
 }
 public class Game {
  public int Size, Seed, Position, Moves, Seconds;
  public bool Paused;
  public bool[] Open;
  public HashSet<int> Keys=new HashSet<int>();
  public HashSet<int> Collected=new HashSet<int>();
  public int Exit { get { return Size*Size-Size-2; } }
  public bool Won { get { return Position==Exit && Collected.Count==Keys.Count; } }
  public Game(int size,int seed) {
   if(size!=15 && size!=21 && size!=31) throw new ArgumentException("Размер должен быть 15, 21 или 31.");
   Size=size; Seed=seed; Position=size+1; Open=new bool[size*size];
   Random random=new Random(seed); Stack<int> stack=new Stack<int>();
   Open[Position]=true; stack.Push(Position);
   while(stack.Count>0) {
    int current=stack.Peek(),x=current%size,y=current/size;
    List<int> next=new List<int>();
    if(x>2 && !Open[current-2]) next.Add(current-2);
    if(x<size-3 && !Open[current+2]) next.Add(current+2);
    if(y>2 && !Open[current-2*size]) next.Add(current-2*size);
    if(y<size-3 && !Open[current+2*size]) next.Add(current+2*size);
    if(next.Count==0) { stack.Pop(); continue; }
    int target=next[random.Next(next.Count)]; Open[target]=true; Open[(current+target)/2]=true; stack.Push(target);
   }
   List<int> cells=Enumerable.Range(0,Open.Length).Where(i=>Open[i] && i!=Position && i!=Exit).ToList();
   for(int i=0;i<3;i++) { int k=random.Next(cells.Count); Keys.Add(cells[k]); cells.RemoveAt(k); }
  }
  public IEnumerable<int> Neighbors(int p) {
   int x=p%Size,y=p/Size;
   if(x>0 && Open[p-1]) yield return p-1;
   if(x<Size-1 && Open[p+1]) yield return p+1;
   if(y>0 && Open[p-Size]) yield return p-Size;
   if(y<Size-1 && Open[p+Size]) yield return p+Size;
  }
  public bool Move(int dx,int dy) {
   if(Paused || Won || Math.Abs(dx)+Math.Abs(dy)!=1) return false;
   int target=Position+dx+dy*Size;
   if(!Neighbors(Position).Contains(target)) return false;
   Position=target; Moves++; if(Keys.Contains(target)) Collected.Add(target); return true;
  }
  // BFS: каждый узел посещается один раз, родители хранятся в массиве.
  public List<int> Route(int target) {
   if(target<0 || target>=Open.Length || !Open[target]) return new List<int>();
   int[] parent=Enumerable.Repeat(-1,Open.Length).ToArray();
   Queue<int> queue=new Queue<int>(); queue.Enqueue(Position); parent[Position]=Position;
   while(queue.Count>0) { int p=queue.Dequeue(); if(p==target) break;
    foreach(int n in Neighbors(p)) if(parent[n]<0) { parent[n]=p; queue.Enqueue(n); }
   }
   if(parent[target]<0) return new List<int>();
   List<int> result=new List<int>(); for(int p=target;p!=Position;p=parent[p]) result.Add(p);
   result.Add(Position); result.Reverse(); return result;
  }
  public List<int> Hint() {
   List<int> best=null;
   foreach(int k in Keys.OrderBy(k=>k)) if(!Collected.Contains(k)) { var route=Route(k); if(best==null || route.Count<best.Count) best=route; }
   return best ?? Route(Exit);
  }
  public void Save(string path) {
   var data=new SaveData { Size=Size,Seed=Seed,Position=Position,Moves=Moves,Seconds=Seconds,Collected=Collected.OrderBy(k=>k).ToArray() };
   string temp=path+".tmp"; Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
   try { using(var stream=File.Create(temp)) new DataContractJsonSerializer(typeof(SaveData)).WriteObject(stream,data);
    if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path);
   } finally { if(File.Exists(temp)) File.Delete(temp); }
  }
  public static Game Load(string path) {
   if(new FileInfo(path).Length>65536) throw new InvalidDataException("Слишком большой файл сохранения.");
   SaveData d; using(var stream=File.OpenRead(path)) d=(SaveData)new DataContractJsonSerializer(typeof(SaveData)).ReadObject(stream);
   if(d==null || d.Version!=1 || d.Moves<0 || d.Seconds<0 || d.Collected==null) throw new InvalidDataException("Некорректное сохранение.");
   Game game=new Game(d.Size,d.Seed);
   if(d.Position<0 || d.Position>=game.Open.Length || !game.Open[d.Position] || d.Collected.Distinct().Count()!=d.Collected.Length || d.Collected.Any(k=>!game.Keys.Contains(k))) throw new InvalidDataException("Некорректные данные игры.");
   game.Position=d.Position; game.Moves=d.Moves; game.Seconds=d.Seconds; game.Collected=new HashSet<int>(d.Collected); return game;
  }
 }
}
