using IdleMiner.Properties;

namespace IdleMiner
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
         System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
         this.minerSettingsGroup = new System.Windows.Forms.GroupBox();
         this.hideLaunchCheckbox = new System.Windows.Forms.CheckBox();
         this.tabControl = new System.Windows.Forms.TabControl();
         this.tabPageAdvanced = new System.Windows.Forms.TabPage();
         this.minerSettingsGroup.SuspendLayout();
         this.tabControl.SuspendLayout();
         this.SuspendLayout();
         // 
         // minerSettingsGroup
         // 
         this.minerSettingsGroup.Controls.Add(this.hideLaunchCheckbox);
         this.minerSettingsGroup.Controls.Add(this.tabControl);
         this.minerSettingsGroup.Location = new System.Drawing.Point(2, 2);
         this.minerSettingsGroup.Name = "minerSettingsGroup";
         this.minerSettingsGroup.Size = new System.Drawing.Size(281, 205);
         this.minerSettingsGroup.TabIndex = 1;
         this.minerSettingsGroup.TabStop = false;
         this.minerSettingsGroup.Text = "Miner Settings";
         // 
         // hideLaunchCheckbox
         // 
         this.hideLaunchCheckbox.AutoSize = true;
         this.hideLaunchCheckbox.Checked = true;
         this.hideLaunchCheckbox.CheckState = System.Windows.Forms.CheckState.Checked;
         this.hideLaunchCheckbox.Location = new System.Drawing.Point(145, 16);
         this.hideLaunchCheckbox.Name = "hideLaunchCheckbox";
         this.hideLaunchCheckbox.Size = new System.Drawing.Size(128, 17);
         this.hideLaunchCheckbox.TabIndex = 1;
         this.hideLaunchCheckbox.Text = "Hide launch window?";
         this.hideLaunchCheckbox.UseVisualStyleBackColor = true;
         // 
         // tabControl
         // 
         this.tabControl.Controls.Add(this.tabPageAdvanced);
         this.tabControl.Location = new System.Drawing.Point(6, 19);
         this.tabControl.Name = "tabControl";
         this.tabControl.SelectedIndex = 0;
         this.tabControl.Size = new System.Drawing.Size(271, 180);
         this.tabControl.TabIndex = 0;
         // 
         // tabPageAdvanced
         // 
         this.tabPageAdvanced.Location = new System.Drawing.Point(4, 22);
         this.tabPageAdvanced.Name = "tabPageAdvanced";
         this.tabPageAdvanced.Padding = new System.Windows.Forms.Padding(3);
         this.tabPageAdvanced.Size = new System.Drawing.Size(263, 154);
         this.tabPageAdvanced.TabIndex = 1;
         this.tabPageAdvanced.Text = global::IdleMiner.Properties.Resources.Advanced;
         this.tabPageAdvanced.UseVisualStyleBackColor = true;
         // 
         // MainForm
         // 
         this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
         this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
         this.ClientSize = new System.Drawing.Size(286, 215);
         this.Controls.Add(this.minerSettingsGroup);
         this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
         this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
         this.MaximizeBox = false;
         this.MinimizeBox = false;
         this.Name = "MainForm";
         this.Text = "IdleMiner";
         this.TopMost = true;
         this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainFormFormClosing);
         this.Shown += new System.EventHandler(this.MainFormShown);
         this.minerSettingsGroup.ResumeLayout(false);
         this.minerSettingsGroup.PerformLayout();
         this.tabControl.ResumeLayout(false);
         this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.GroupBox minerSettingsGroup;
        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage tabPageAdvanced;
        private System.Windows.Forms.CheckBox hideLaunchCheckbox;
    }
}

