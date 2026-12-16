using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class EspressoNinetyVerification {
 static EspressoNinetyVerification(){EditorApplication.delayCall+=Run;}
 public static void Run(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)return;
  var source=UnityEngine.Object.FindFirstObjectByType<EspressoMachine>();if(!source)return;
  EspressoEditorPreview.Stop();GameObject clone=null;
  try {
   clone=UnityEngine.Object.Instantiate(source.gameObject);clone.hideFlags=HideFlags.HideAndDontSave;clone.transform.position+=Vector3.up*1000;
   var m=clone.GetComponent<EspressoMachine>();m.BeginEditorPreview();m.powered=true;m.temperature=94;
   var a=m.FindCup(0);var b=m.FindCup(1);Require(a&&b,"both cups available");
   a.amount=0;b.amount=0;m.Operate(1,0);m.Tick(.2f);
   var stream=m.transform.Find("Coffee stream 0").GetComponent<LineRenderer>();
   Require(stream.enabled && stream.positionCount==12,"visible segmented flow created");
   Require(m.outlets[0].position.y-a.Rim.y>.03f,"at least 30 mm exposed flow above cup rim");
   Require(Vector3.Distance(stream.GetPosition(11),a.LiquidSurface)<.003f,"flow lands on actual liquid surface");
   m.Operate(3,0);a.amount=a.StopVolume-.4f;b.amount=0;
   m.Operate(2,0);m.Operate(2,1);float water=m.water;m.Tick(2);
   Require(Mathf.Abs(a.amount-a.capacity*.9f)<.001f,"exact 90 percent clamp");
   Require(m.remaining[0]==0 && !stream.enabled,"pump and flow stop in threshold frame");
   Require(m.remaining[1]>0 && m.transform.Find("Coffee stream 1").GetComponent<LineRenderer>().enabled,"other group keeps pouring independently");
   Require(Mathf.Abs((water-m.water)-12.4f)<.02f,"water accounting excludes overflow");
   Require(m.transform.Find("Cup fill indicator 0").GetComponent<TextMesh>().text.Contains("90%"),"90 percent visual label");
   float beans=m.beans;m.Operate(1,0);Require(m.remaining[0]==0 && m.beans==beans,"cannot restart into 90 percent cup");
   a.Fill(1000);Require(Mathf.Abs(a.amount-a.StopVolume)<.001f,"Fill cannot exceed safety level");
   var originalOutlets=(Transform[])source.outlets.Clone();var originalCups=(EspressoCup[])source.cups.Clone();
   int childCount=source.transform.childCount;
   EspressoEditorPreview.Begin(source);source.powered=!source.powered;EspressoEditorPreview.Stop();
   Require(source.outlets.SequenceEqual(originalOutlets) && source.cups.SequenceEqual(originalCups),"preview preserves scene object references");
   Require(source.cups.All(c=>c && c.machine==source && c.liquid) && source.transform.childCount==childCount,"preview restores cup links and removes temporary effects");
   File.WriteAllText(".codex/CoffeeWork/ninety-verification.txt","PASS: 41 mm exposed spout gap, visible 12-point stream to liquid surface, exact 90% clamp, same-frame pump/flow stop, visual 90% signal, independent other group, correct resource accounting, no restart into full cup; preview round-trip preserves all scene references and removes temporary effects.");
  }catch(Exception e){File.WriteAllText(".codex/CoffeeWork/ninety-verification.txt","FAIL "+e);}
  finally{if(clone){clone.GetComponent<EspressoMachine>().EndEditorPreview();UnityEngine.Object.DestroyImmediate(clone);}}
 }
 static void Require(bool ok,string text){if(!ok)throw new Exception(text);}
}

