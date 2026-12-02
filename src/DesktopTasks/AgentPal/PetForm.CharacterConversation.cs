using System;

namespace AgentPal
{
    internal sealed partial class PetForm
    {
        private bool CanStopConversation(ActivityRecord record)
        {return record!=null&&Object.ReferenceEquals(record,currentActivity)&&claudeRunner.IsRunning&&!conversationStopRequested;}

        private bool StopConversation(ActivityRecord record)
        {
            if(!CanStopConversation(record))return false;
            conversationStopRequested=true;
            try
            {
                if(!claudeRunner.RequestStop()){conversationStopRequested=false;RefreshActivities();return false;}
                record.State="正在停止";record.StatusDetail=null;record.Updated=DateTime.Now;
                replyBubble.SetStatus(UiLanguage.Text("正在停止"));RefreshActivities();return true;
            }
            catch(Exception error)
            {
                if(!(error is InvalidOperationException)&&!(error is System.ComponentModel.Win32Exception))throw;
                conversationStopRequested=false;RefreshActivities();
                System.Windows.Forms.MessageBox.Show(activityTray,UiLanguage.Text("无法结束本次回复")+"\n"+error.Message,"AgentPal");return false;
            }
        }

        private void FinishStoppedConversation()
        {
            conversationStopRequested=false;brainRequestActive=false;brainResponse.Length=0;
            currentActivity.StatusDetail=null;currentActivity.MarkStoppedByUser();
            if(!replyBubble.HasReply)replyBubble.ReplaceReply(UiLanguage.Text("本次回复已由你结束。"));
            replyBubble.FlushPendingReply();replyBubble.SetStatus(UiLanguage.Text("已停止"));
            CompleteCurrentActivity("已停止");
            claudeBusy=false;CancelWander();SetState("idle");SetTrayText(UiLanguage.Text("本次回复已由你结束。"));
        }

        private ActivityRecord BeginCharacterConversation(PetCharacter character, string directory)
        {
            ActivityRecord record = activities.Find(delegate(ActivityRecord item)
            {
                return item.CharacterConversation && String.Equals(item.CharacterId, character.Id, StringComparison.OrdinalIgnoreCase);
            });
            if (record == null)
            {
                record = new ActivityRecord { CharacterId = character.Id, CharacterConversation = true, Output = "" };
                activities.Insert(0, record);
            }
            if (!String.Equals(record.WorkingDirectory, directory, StringComparison.OrdinalIgnoreCase)) record.SessionId = null;
            record.Title = character.Name;
            record.WorkingDirectory = directory;
            record.State = "正在运行";
            record.Updated = DateTime.Now;
            record.Unread = false;
            currentActivity = lastReplyActivity = record;
            while (activities.Count > 30)
            {
                int remove = activities.FindLastIndex(delegate(ActivityRecord item) { return !item.CharacterConversation; });
                if (remove < 0) break;
                activities.RemoveAt(remove);
            }
            return record;
        }
    }
}
