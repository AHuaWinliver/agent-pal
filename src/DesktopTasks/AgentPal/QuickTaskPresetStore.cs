// SPDX-License-Identifier: Apache-2.0
using System;using System.IO;
namespace AgentPal
{
 internal sealed class QuickTaskPresetData{public string Text;}
 internal static class QuickTaskPresetStore
 {
  static string FilePath{get{return Path.Combine(Program.StateDirectory,"quick-task-preset.json");}}
  internal static string Load(){try{var data=WorkshopFiles.Load<QuickTaskPresetData>(FilePath);return data.Text??QuickTaskLaunch.BuiltInPreset;}catch(IOException){return QuickTaskLaunch.BuiltInPreset;}catch(ArgumentException){return QuickTaskLaunch.BuiltInPreset;}}
  internal static void Save(string value){if(value==null||value.Length>2000||value.IndexOf('\0')>=0)throw new ArgumentException("Invalid task preset");WorkshopFiles.Save(FilePath,new QuickTaskPresetData{Text=value});}
 }
}
