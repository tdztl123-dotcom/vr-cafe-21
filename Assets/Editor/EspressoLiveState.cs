using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class EspressoLiveState {
 static double next;
 static EspressoLiveState(){EditorApplication.update+=Write;}
 static void Write(){
  if(!EditorApplication.isPlaying || EditorApplication.timeSinceStartup<next)return;
  next=EditorApplication.timeSinceStartup+1;
  var m=Object.FindFirstObjectByType<EspressoMachine>();if(!m)return;
  File.WriteAllText(".codex/CoffeeWork/live-state.txt","Power="+m.powered+" temperature="+m.temperature+" steam="+m.steaming+" water="+m.water+" beans="+m.beans+" brewing="+string.Join(",",m.remaining)+"\n"+m.message+"\n"+string.Join("\n",m.cups.Where(c=>c).Select(c=>c.name+" ml="+c.amount.ToString("F1")+" pos="+c.transform.position.ToString("F3")+" upright="+c.Upright+" dock="+c.dock)));
 }
}
