using com.strava.v3.api.Activities;
using Dynastream.Fit;
using Spectre.Console;
using Spectre.Console.Rendering;
using SpectreConsoleExtensions;
using StravaTools;
using StravaTools.Common;
using StravaTools.Helpers;
using StravaTools.Utilities.Configuration;
using System.Text;
using static StravaTools.Helpers.StravaHelper;

namespace interactive_cli_menu
{
    internal static class Constants
    {
        internal const int LAST_ACTIVITIES_NUM = 5;

        internal const string SelectedCommandVar = "SelectedCommandVar";

        internal const string AssociatedIDToIndexVar = "AssociatedLocalToID";
        internal const string FixedActivityIDsVar = "FixedActivityIDs";

        internal const string SelectedDirectoryRootVar = "SelectedDirectoryRoot";
        internal const string GatheredFitFilesVar = "GatheredFitFiles";
        internal const string SelectedFitFilesVar = "SelectedFitFiles";
        internal const string SelectedDownloadedFitFilesVar = "SelectedDownloadedFitFilesVar"; 
        internal const string SelectedActivitiesVar = "SelectedActivities";
        //internal const string GatheredActivityIDsVar = "GatheredActivityIDs";
        internal const string GatheredActivitySummariesVar = "GatheredActivitySummaries";
        internal const string FixScopeVar = "FixScope";
        internal const string DateRangeVar = "DateRange";
        internal const string QueryTypeVar = "QueryType";

        internal const string SelectedDirectoryRootTitle = "Select Root Directory";
        internal const string SelectQueryTypeTitle = "Select Query Type";
        internal const string SelectActivitiesTitle = "Select Activities";

        internal const string ErrorsVar = "Errors";

        internal const string ActivityUnknownID = "<unknown>";
    }

    internal class Blackboard
    {
        internal Dictionary<string, object?> Values { get; set; }

        internal Blackboard() 
        {
            Values = new Dictionary<string, object?>();
        }

        internal T Get<T>(string key)
        {
            if(Values.TryGetValue(key, out object? val))
            {
                return (T)val!;
            }
            else
            {
                return default!;
            }
        }

        internal void Set<T>(string key, T value)
        {
            Values[key] = value;
        }

        internal bool HasKey(string key)
        {
            return Values.ContainsKey(key);
        }
    }

    public enum MenuTransitionType
    {
        FROM,
        TO,
        UNKNOWN
    }

    internal class MenuTransition
    {
        internal UIMenu Menu { get; set; } = null!;
        internal MenuTransitionType Type { get; set; } = MenuTransitionType.UNKNOWN;
    }

    internal class UIContext
    {
        internal WorkContext work_ctx = null!;
        internal Stack<UIMenu> menu_stack = new Stack<UIMenu>();
        internal Queue<MenuTransition> menu_queue = new Queue<MenuTransition>();
        internal Blackboard blackboard = new Blackboard();

        internal string GetBreadcrumb()
        {
            string title = "";
            if (menu_stack.Count == 0) return "";
            UIMenu[] menus = menu_stack.ToArray();
            title = menus[0].Title;
            for(int i = 1; i < menus.Length; i++)
            {
                title += "->" + menus[i].Title;
            }
            return title;
        }

        internal void TransitionTo(UIMenu menu, object? lctx = null)
        {
            menu_queue.Enqueue(new MenuTransition()
            {
                Menu = menu,
                Type = MenuTransitionType.TO,
            });
        }

        internal void TransitionFrom()
        {
            menu_queue.Enqueue(new MenuTransition()
            {
                Type = MenuTransitionType.FROM,
            });
        }
    }

    public enum MenuResult { Completed, Back, Cancel }

    interface IUIMenu
    {
        MenuResult Result { get; set; }
        UIMenu Parent { get; set; }

        Action<UIMenu, UIContext> Show { get; set; }
        Action<UIMenu, UIContext> OnEnter { get; set; }
        Action<UIMenu, UIContext> OnExit { get; set; }
        Action<UIMenu, UIContext, UIMenu> Update { get; set; }
    }

    internal class UIMenu : IUIMenu
    {
        internal static void Empty(UIMenu self, UIContext context) { }
        internal static void Empty(UIMenu self, UIContext context, UIMenu menu) { }

        public string? Title { get; set; }
        public bool RequestExit;
        public bool RequestBacktrack;

        public MenuResult Result { get; set; } = MenuResult.Completed;


        public void Complete() { Result = MenuResult.Completed; RequestBacktrack = true; }
        public void GoBack() { Result = MenuResult.Back; RequestBacktrack = true; }
        public void Cancel() { Result = MenuResult.Cancel; RequestBacktrack = true; }

        public UIMenu Parent { get; set; } = null!;

        public Action<UIMenu, UIContext> Show { get; set; } = Empty;
        public Action<UIMenu, UIContext> OnEnter { get; set; } = Empty;
        public Action<UIMenu, UIContext> OnExit { get; set; } = Empty;

        public Action<UIMenu, UIContext, UIMenu> Update { get; set; } = Empty;
    }

    internal enum StepAction { Continue, Push, Back, Cancel, DoubleBack }
    internal readonly record struct StepResult(StepAction Action, UIMenu? Menu = null);

    internal sealed class MenuFlowBuilder
    {
        private readonly List<Func<UIContext, string, StepResult>> _steps = new();

        // ---- menu steps ----
        public MenuFlowBuilder Initial(Func<UIContext, string, UIMenu> menu) => Then(menu);

        public MenuFlowBuilder Initial(Func<UIMenu> menu)
        {
            _steps.Add((ctx, title)=> { return new StepResult(StepAction.Push, menu()); });
            return this;
        }

        public MenuFlowBuilder If(Func<UIContext, bool> cond,
                                  Func<UIContext, string, UIMenu> thenMenu,
                                  Func<UIContext, string, UIMenu>? elseMenu = null)
        {
            _steps.Add((ctx, title) =>
            {
                var m = cond(ctx) ? thenMenu(ctx, title) : elseMenu?.Invoke(ctx, title);
                return m is null ? new StepResult(StepAction.Continue) : new StepResult(StepAction.Push, m);
            });
            return this;
        }

        public MenuFlowBuilder If(Func<UIContext, bool> cond,
                                  Func<UIMenu> thenMenu,
                                  Func<UIMenu>? elseMenu = null)
        {
            _steps.Add((ctx, title) =>
            {
                var m = cond(ctx) ? thenMenu : elseMenu;
                return m is null ? new StepResult(StepAction.Continue) : new StepResult(StepAction.Push, m());
            });
            return this;
        }

        public MenuFlowBuilder If(Func<UIContext, bool> cond,
                                  Action<UIContext> thenMenu,
                                  Action<UIContext>? elseMenu = null)
        {
            _steps.Add((ctx, title) =>
            {
                if (cond(ctx)) thenMenu(ctx);
                else elseMenu?.Invoke(ctx);
                return new StepResult(StepAction.Continue);
            });
            return this;
        }


        public MenuFlowBuilder Then(Func<UIMenu> menu)
        {
            _steps.Add((ctx, title) => new StepResult(StepAction.Push, menu()));
            return this;
        }
        
        public MenuFlowBuilder Then(Func<UIContext, string, UIMenu> menu)
        {
            _steps.Add((ctx, title) => new StepResult(StepAction.Push, menu(ctx, title)));
            return this;
        }

        // ---- transient steps ----
        public MenuFlowBuilder Run(Action<UIContext> action)
        {
            _steps.Add((ctx, title) => { action(ctx); return new StepResult(StepAction.Continue); });
            return this;
        }

        // Precondition failed: show the message and go back to the previous menu
        public MenuFlowBuilder Guard(Func<UIContext, bool> ok, string message, bool double_back = false)
        {
            _steps.Add((ctx, title) =>
            {
                if (ok(ctx)) return new(StepAction.Continue);
                AnsiConsole.Status()
                    .Start($"[yellow]{Markup.Escape(message)}[/]", ctx =>
                    {
                        // Simulate grinding
                        Thread.Sleep(5000);
                    });
                return new( (double_back) ? StepAction.DoubleBack : StepAction.Back);
            });
            return this;
        }

        public UIMenu Build(string title, UIMenu? parent = null)
        {
            var steps = _steps.ToArray();
            var history = new List<int>();   // indices of steps that pushed a menu
            int next = 0;
            UIMenu flow = null!;

            void Leave(UIContext ctx, MenuResult result)
            {
                flow.Result = result;        // so an outer flow knows how we exited
                ctx.TransitionFrom();
            }

            // Re-show the most recent menu step, or leave the flow if there is none
            void StepBack(UIContext ctx, int steps = 1)
            {
                if (history.Count == 0) { Leave(ctx, MenuResult.Back); return; }
                next = history[^steps];
                for (int i = 1; i < steps+1; i++)
                {
                    history.RemoveAt(history.Count - i);   // Advance re-adds it when it pushes
                }
                Advance(ctx);
            }

            void Advance(UIContext ctx)
            {
                while (next < steps.Length)
                {
                    int at = next++;
                    var r = steps[at](ctx,null!);

                    switch (r.Action)
                    {
                        case StepAction.Continue: continue;
                        case StepAction.Back: StepBack(ctx); return;
                        case StepAction.DoubleBack: StepBack(ctx, 2); return;
                        case StepAction.Cancel: Leave(ctx, MenuResult.Cancel); return;
                        case StepAction.Push:
                            history.Add(at);
                            r.Menu!.Parent ??= flow;
                            ctx.TransitionTo(r.Menu);
                            return;
                    }
                }
                Leave(ctx, MenuResult.Completed);
            }

            flow = UIMenuController.Create(title,
                parent: parent,
                onEnter: (self, ctx) => { history.Clear(); next = 0; Advance(ctx); },
                update: (child, ctx, self) =>
                {
                    if (ctx.menu_stack.Contains(child)) return;      // child just entered

                    switch (child.Result)
                    {
                        case MenuResult.Completed:
                            Advance(ctx);
                            break;
                        case MenuResult.Back:
                            history.RemoveAt(history.Count - 1);     // drop the child that just exited
                            StepBack(ctx);                           // then re-show the one before it
                            break;
                        case MenuResult.Cancel:
                            Leave(ctx, MenuResult.Cancel);
                            break;
                    }
                });

            return flow;
        }
    }

    public enum FixScope
    {
        LOCAL,
        REMOTE,
        UNKNOWN
    }

    internal static class Menus
    {
        private struct FixEntry
        {
            public int RowIndex;
            public string ID;
            public ActivitySummary Summary;
            public string ActivityName;
            public System.DateTime ActivityStarted;
            public FileInfo File;
            public int Steps;
            public bool Fixed;
        }

        internal static UIMenu ReportErrors() => UIMenuController.Create(title: "Reporting Errors"
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                List<string> errors = ctx.blackboard.Get<List<string>>(Constants.ErrorsVar);

                foreach (string error in errors)
                {
                    AnsiConsole.MarkupLine($"[red]{error}[/]");
                }

                if(AnsiConsole.Confirm("Ready to finish"))
                {
                    menu.Complete();
                }
            });

        internal static UIMenu UploadFiles() => UIMenuController.Create(title: "Uploading Fixed Activities"
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                List<FixEntry> fix_entries = ctx.blackboard.Get<List<FixEntry>>(Constants.FixedActivityIDsVar);
                List<string> errors = ctx.blackboard.Get<List<string>>(Constants.ErrorsVar);

                AnsiConsole.Status()
                    .StartAsync(menu.Title!, async ctx =>
                    {
                        foreach (FixEntry activity in fix_entries!)
                        {
                            if (!activity.Fixed) continue;

                            string activity_id = activity.ID;
                            FileInfo activity_file = activity.File;

                            ctx.Status($"Deleting existing Activity for Activity ID: {activity}");
                            await StravaHelper.DeleteActivityInBrowser(activity_id);
                            bool deleted = true;
                            if (!deleted)
                            {
                                errors.Add($"Could not delete Activity ID: {activity}.");
                                continue;
                            }

                            ctx.Status($"Uploading fixed activity file({activity_file.Name}) for Activity ID: {activity}");
                            await StravaHelper.UploadActivityInBrowser(activity_file);
                            bool uploaded = true;
                            if (!uploaded)
                            {
                                errors.Add($"Activity ID: {activity} Filename: {activity_file.Name}\nCould not upload!");
                                continue;
                            }
                            Thread.Sleep(2000);
                        }

                        ctx.Status($"[green]Finished fixing![/]");
                        Thread.Sleep(3000);
                    });

                ctx.blackboard.Set(Constants.ErrorsVar, errors);
                menu.Complete();
            });

        internal static UIMenu FixFiles() => UIMenuController.Create(title: "Fixing Local Files"
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                FixScope scope = ctx.blackboard.Get<FixScope>(Constants.FixScopeVar);

                string[] statuses = [
                    "[yellow]Pending[/]",
                    "[blue]In Progress[/]",
                    "[green]Complete[/]",
                    "[red]Error[/]"
                ];

                List<FixEntry> fix_entries = new List<FixEntry>();

                List<string> errors = new List<string>();

                var table = new Table();
                table.AddColumn("Name");
                table.AddColumn("Start Date");
                table.AddColumn("Steps");
                table.AddColumn("Status");
                table.AddColumn("Error");

                //LOCAL SCENARIO
                if (scope == FixScope.LOCAL)
                {
                    List<FileInfo> selected_fit_files = ctx.blackboard.Get<List<FileInfo>>(Constants.SelectedFitFilesVar);

                    foreach (FileInfo fit_file in selected_fit_files)
                    {
                        AnsiConsole.Clear();
                        AnsiConsole.Write(table);

                        string name = Path.GetFileNameWithoutExtension(fit_file.Name);

                        int last_underscore_index = name.LastIndexOf('_');
                        string dt_pattern = "yyyy_MM_dd_hh_mm";

                        ReadOnlySpan<char> dt_str = name.AsSpan();

                        System.DateTime date_start = System.DateTime.ParseExact(s: dt_str.Slice(0, last_underscore_index), format: dt_pattern, provider: null);
                        string activity_name = dt_str.Slice(last_underscore_index + 1, name.Count() - (last_underscore_index + 1)).ToString();

                        DownloadedFit files = StravaHelper.GetDownloadedFitPair(fit_file);

                        if (!files.Backup.Exists) 
                        {
                            errors.Add($"Activity Filename: {files.Backup.Name} does not exist. Wasn't downloaded properly.");
                            table.AddRow(activity_name, date_start.ToString("f"), "-", statuses[3], "Source file does not exist, likely not downloaded or errored during download.");
                        }
                        else
                        {
                            {//Copy
                                files.Backup.CreationTime = date_start;
                                files.Backup.LastWriteTime = date_start;
                                files.Backup.CopyTo(files.Main.FullName);
                                files.Main.CreationTime = date_start;
                                files.Main.LastWriteTime = date_start;
                                files.Main.Refresh();
                            }

                            int steps = 0;
                            try
                            {
                                steps = AnsiConsole.Ask<int>($"Please enter the steps for Activity: {files.Main.Name}");
                            }
                            catch (Exception e) { Console.Error.Write(e.ToString());}

                            if(steps <= 0)
                            {
                                errors.Add($"Activity Filename: {files.Main.Name} Steps: {steps}\nSteps were incorrect");
                                table.AddRow(activity_name, date_start.ToString("f"), steps.ToString(), statuses[3], "Invalid steps given");
                            }
                            else 
                            {
                                FixEntry entry = new FixEntry()
                                {
                                    RowIndex = table.Rows.Count,
                                    ID = Constants.ActivityUnknownID,
                                    File = files.Main,
                                    Steps = steps,
                                    ActivityName = activity_name,
                                    ActivityStarted = date_start,
                                };
                                fix_entries.Add(entry);
                                table.AddRow(activity_name, date_start.ToString("f"), steps.ToString(), statuses[0], "");
                            }
                        }                       
                    }

                    AnsiConsole.Live(table)
                        .Start(live_ctx =>
                        {
                            live_ctx.Refresh();

                            Thread.Sleep(1000);

                            for (int i = 0; i < table.Rows.Count; i++)
                            {
                                FixEntry entry= fix_entries.Find(x=>x.RowIndex == i);
                                FileInfo fit_file = entry.File;
                                if (fit_file == null!
                                || errors.Any(x => x.Contains(fit_file.Name)))
                                {
                                    entry.Fixed = false;
                                    continue;
                                }

                                table.UpdateCell(i, 3, statuses[1]);
                                live_ctx.Refresh();
                                Thread.Sleep(5000);


                                //FitHelper.FixLocalActivity(fit_file, fix_entries[i].Steps, ctx.work_ctx.CancellationTokenSource);
                                bool has_new_error = Random.Shared.NextDouble() > 0.5;//ctx.work_ctx.CancellationTokenSource.IsCancellationRequested;
                                entry.Fixed = !has_new_error;
                                if (has_new_error) //Error
                                {
                                    table.UpdateCell(i, 3, statuses[3]);
                                    table.UpdateCell(i, 4, "Some error happened");
                                }
                                else
                                {
                                    table.UpdateCell(i, 3, statuses[2]);
                                    table.UpdateCell(i, 4, "");
                                }

                                live_ctx.Refresh();
                                Thread.Sleep(1000);
                            }

                            live_ctx.Refresh();

                            Thread.Sleep(1000);
                        });
                }
                else //REMOTE SCENARIO
                {
                    //foreach (string activity in selected_downloaded!)
                    //{
                    //    if (!association.ContainsKey(activity))
                    //    {
                    //        continue;
                    //    }

                    //    int assoc_index = association[activity];
                    //    FileInfo activity_file = selected_summaries[assoc_index];

                    //    int steps = AnsiConsole.Ask<int>($"Please enter the steps for Activity ID: {activity}({activity_file.Name})");

                    //    if (steps != 0)
                    //    {
                    //        fix_entries.Add(new FixEntry()
                    //        {
                    //            ID = activity,
                    //            File = activity_file,
                    //            Steps = steps
                    //        });
                    //    }
                    //    else
                    //    {
                    //        errors.Add($"Activity ID: {activity} Filename: {activity_file.Name} Steps: {steps}\nSteps were incorrect");
                    //    }
                    //    Thread.Sleep(2000);
                    //}

                    List<ActivitySummary> selected_summaries = ctx.blackboard.Get<List<ActivitySummary>>(Constants.SelectedActivitiesVar);
                    List<DownloadedFit> selected_downloaded = ctx.blackboard.Get<List<DownloadedFit>>(Constants.SelectedDownloadedFitFilesVar);

                    for(int i=0;i<selected_summaries.Count;i++)
                    {
                        ActivitySummary summary = selected_summaries[i];
                        DownloadedFit files = selected_downloaded[i];

                        AnsiConsole.Clear();
                        AnsiConsole.Write(table);

                        System.DateTime date_start = System.DateTime.ParseExact(s: summary.StartDateLocal, format: StravaHelper.v1_datetime_pattern, provider: null);

                        FixEntry entry = new FixEntry()
                        {
                            RowIndex = table.Rows.Count,
                            ID = summary.Id.ToString(),
                            File = files.Main,
                            Steps = -1,
                            ActivityName = summary.Name,
                            ActivityStarted = date_start,
                            Summary = summary,
                            Fixed = false
                        };

                        if (!files.Backup.Exists)
                        {
                            errors.Add($"Activity Filename: {files.Backup.Name} does not exist. Wasn't downloaded properly.");
                            table.AddRow(summary.Name, date_start.ToString("f"), "-", statuses[3], "Source file does not exist, likely not downloaded or errored during download.");
                        }
                        else
                        {
                            {//Copy
                                files.Backup.CreationTime = date_start;
                                files.Backup.LastWriteTime = date_start;
                                files.Backup.CopyTo(files.Main.FullName);
                                files.Main.CreationTime = date_start;
                                files.Main.LastWriteTime = date_start;
                                files.Main.Refresh();
                            }

                            int steps = 0;
                            try
                            {
                                steps = AnsiConsole.Ask<int>($"Please enter the steps for Activity: {files.Main.Name}");
                            }
                            catch (Exception e) { Console.Error.Write(e.ToString()); }

                            if (steps <= 0)
                            {
                                errors.Add($"Activity Filename: {files.Main.Name} Steps: {steps}\nSteps were incorrect");
                                table.AddRow(summary.Name, date_start.ToString("f"), steps.ToString(), statuses[3], "Invalid steps given");
                            }
                            else
                            {
                                entry.Steps = steps;
                                fix_entries.Add(entry);
                                table.AddRow(summary.Name, date_start.ToString("f"), steps.ToString(), statuses[0], "");
                            }
                        }
                    }

                    AnsiConsole.Live(table)
                        .Start(live_ctx =>
                        {
                            live_ctx.Refresh();

                            Thread.Sleep(1000);

                            for (int i = 0; i < table.Rows.Count; i++)
                            {
                                FixEntry entry = fix_entries.Find(x => x.RowIndex == i);
                                FileInfo fit_file = entry.File;
                                if (fit_file == null!
                                || errors.Any(x => x.Contains(fit_file.Name)))
                                {
                                    continue;
                                }

                                table.UpdateCell(i, 3, statuses[1]);
                                live_ctx.Refresh();
                                Thread.Sleep(5000);


                                //FitHelper.FixLocalActivity(fit_file, fix_entries[i].Steps, ctx.work_ctx.CancellationTokenSource);
                                bool has_new_error = Random.Shared.NextDouble() > 0.5;//ctx.work_ctx.CancellationTokenSource.IsCancellationRequested;
                                entry.Fixed = !has_new_error;

                                if (has_new_error) //Error
                                {
                                    table.UpdateCell(i, 3, statuses[3]);
                                    table.UpdateCell(i, 4, "Some error happened");
                                }
                                else
                                {
                                    table.UpdateCell(i, 3, statuses[2]);
                                    table.UpdateCell(i, 4, "");
                                }

                                live_ctx.Refresh();
                                Thread.Sleep(1000);
                            }

                            live_ctx.Refresh();

                            Thread.Sleep(1000);
                        });


                }

                ctx.blackboard.Set(Constants.FixedActivityIDsVar, fix_entries);
                ctx.blackboard.Set(Constants.ErrorsVar, errors);

                menu.Complete();
            });

        internal static UIMenu SelectFixScope() => UIMenuController.Create("Select Fix Scope"
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                {
                    FixScope fix_scope = AnsiConsole.Prompt<FixScope>(new SelectionPrompt<FixScope>()
                                    .Title(menu.Title!)
                                    .AddCancelResult(FixScope.UNKNOWN)
                                    .UseConverter(x => ((x == FixScope.UNKNOWN) ? "Back" : x.ToString()))
                                    .AddChoices(new FixScope[] { FixScope.LOCAL, FixScope.REMOTE, FixScope.UNKNOWN }));

                    if (fix_scope == FixScope.UNKNOWN)
                    {
                        menu.GoBack();
                    }
                    else
                    {
                        ctx.blackboard.Set(Constants.FixScopeVar, fix_scope);
                        menu.Complete();
                    }
                }
            });

        private static DirectoryInfo GetLocalSubDir(DirectoryScope scope, WorkContext wctx)
        {
            switch (scope)
            {
                case DirectoryScope.Original:
                    return wctx.original_backup_dir;
                case DirectoryScope.Modified:
                    return wctx.modified_backup_dir;
                default:
                    return null!;
            }
        }

        internal static UIMenu DownloadActivities() => UIMenuController.Create(title: "Download Activities"
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                string[] statuses = [
                        "[yellow]Pending[/]",
                        "[blue]In Progress[/]",
                        "[green]Complete[/]",
                        "[red]Error[/]"
                    ];

                string command = ctx.blackboard.Get<string>(Constants.SelectedCommandVar);
                bool has_next_step = (!string.IsNullOrEmpty(command) && command == "Fix");
                List<ActivitySummary> selected_activities = new List<ActivitySummary>(ctx.blackboard.Get<List<ActivitySummary>>(Constants.SelectedActivitiesVar));

                List<DownloadedFit> downloaded_activities = new List<DownloadedFit>();

                var table = new Table();
                table.AddColumn("ID");
                table.AddColumn("Name");
                table.AddColumn("Start Date");
                table.AddColumn("Status");
                table.AddColumn("Error");

                foreach(ActivitySummary summary in selected_activities)
                {
                    table.AddRow(summary.Id.ToString(), summary.Name, summary.StartDateLocal, statuses[0], "");
                }

                AnsiConsole.Live(table)
                    .Start(live_ctx =>
                    {
                        live_ctx.Refresh();
                        Thread.Sleep(1000);

                        for(int i=0;i<selected_activities.Count;i++)
                        {
                            table.UpdateCell(i, 3, statuses[1]);
                            live_ctx.Refresh();
                            Thread.Sleep(5000);

                            System.DateTime start_date = System.DateTime.ParseExact(s: selected_activities[i].StartDateLocal, format: StravaHelper.v1_datetime_pattern, provider: null);
                            
                            ActivityInfo acinfo = new()
                            {
                                ActivityID = selected_activities[0].Id.ToString(),
                                ActivityName = selected_activities[0].Name,
                                ActivityStart = start_date
                            };

                            string filename = GetFilenameFromHtmlInput(selected_activities[i].Name, start_date);
                            FileInfo Backup = new FileInfo(Path.Combine(ctx.work_ctx.original_backup_dir.FullName, filename));
                            DownloadedFit files = StravaHelper.GetDownloadedFitPair(Backup);
                            if (!files.Backup.Exists)
                            {
                                DownloadOriginalFit(acinfo, files).GetAwaiter().GetResult();
                                if (!files.Backup.Exists && !files.Main.Exists) //Error
                                {
                                    table.UpdateCell(i, 3, statuses[3]);
                                    table.UpdateCell(i, 4, "Some error happened");
                                }
                                else
                                {
                                    table.UpdateCell(i, 3, statuses[2]);
                                    table.UpdateCell(i, 4, "");
                                }
                            }
                            else
                            {
                                table.UpdateCell(i, 3, statuses[2]);
                                table.UpdateCell(i, 4, "");
                            }
                            if (has_next_step) 
                            {
                                downloaded_activities.Add(files);
                            }
                            live_ctx.Refresh();
                            Thread.Sleep(1000);
                        }

                        live_ctx.Refresh();
                        Thread.Sleep(1000);
                    });

                if (has_next_step)
                {
                    ctx.blackboard.Set(Constants.SelectedDownloadedFitFilesVar, downloaded_activities);
                }
                menu.Complete();
            });

        internal static UIMenu PrintActivityFiles() => UIMenuController.Create(title: "Print Activity Files"
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                List<FileInfo> selected_activities = ctx.blackboard.Get<List<FileInfo>>(Constants.SelectedFitFilesVar);

                FileInfo back_choice = null!;


                SelectionMenu<FileInfo> activity_selection_menu =
                                    new SelectionMenu<FileInfo>()
                                    .AddChoices(selected_activities)
                                    .AddCancelResult(back_choice, addAsChoice: true)
                                    .CommitChoices()//Serves to cache options for faster finds
                                    .UseConverter((f) =>
                                        {
                                            if (f == back_choice) return "Back";
                                            else return f.Name;
                                        })
                                    .HighlightStyle(Color.Yellow)
                                    .EnableSearch()
                                    .InstructionsText(AccessibleListPromptConstants.DumpInstructionsMarkup)
                                    .WrapAround();

                Style instructions_style = new Style().Foreground(Color.Grey);
                Style content_style = new Style(foreground: Color.HotPink, background: Color.Default, decoration: null);
                Text t = new Text(activity_selection_menu.InstructionsText!, instructions_style);

                IRenderable BuildScreen()
                {
                    Rows r = new Rows(activity_selection_menu.GetSearchMarkup(), activity_selection_menu);

                    int minimum_name = 0;
                    foreach(FileInfo f in selected_activities)
                    {
                        minimum_name = int.Max(minimum_name, f.Name.Length);
                    }

                    Layout layout = new Layout();
                    layout.SplitColumns(
                        new Layout("Left").Size(minimum_name + 10),
                        new Layout("Right")
                        );

                    layout["Left"].Update(new Panel(r).Header("Selected Activities").PadRight(2).Expand());
                    layout["Right"].Update(new Panel(t).Header("Activity Content").Expand());

                    return layout;
                }
                                

                AnsiConsole.Live(BuildScreen()).Start(ctx =>
                {
                    ctx.UpdateTarget(BuildScreen());
                    bool selected_back_choice = false;
                    bool cancelled = false;
                    while (!selected_back_choice && !cancelled)
                    {
                        var key = Console.ReadKey(intercept: true);

                        switch (key.Key)
                        {
                            case ConsoleKey.UpArrow: activity_selection_menu.Move(-1); break;
                            case ConsoleKey.DownArrow: activity_selection_menu.Move(1); break;
                            case ConsoleKey.Home: activity_selection_menu.Move(-activity_selection_menu.Index); break;
                            case ConsoleKey.End: activity_selection_menu.Move(int.MaxValue / 2); break;
                            case ConsoleKey.Spacebar:
                            case ConsoleKey.Enter:
                                {
                                    if (activity_selection_menu.SearchEnabled
                                        && key.Key == ConsoleKey.Spacebar
                                        && !string.IsNullOrEmpty(activity_selection_menu.SearchText))
                                    {
                                        break;
                                    }

                                    if (activity_selection_menu.Selected == back_choice)
                                    {
                                        selected_back_choice = true;
                                        break;
                                    }

                                    if (activity_selection_menu.Selected.Exists)
                                    {
                                        FitMessages messages = FitHelper.Decode(activity_selection_menu.Selected);
                                        StringBuilder sb = new StringBuilder(1048576, 524288000);
                                        foreach (FileIdMesg msg in messages.FileIdMesgs)
                                        {
                                            FitHelper.PrintFileIdMesg(sb, msg);
                                        }
                                        t = new Text(sb.ToString(), content_style);
                                        sb.Clear();
                                    }
                                    else
                                    {
                                        t = new Text("Selected activity file does not exist.", content_style);
                                    }
                                }break;
                            case ConsoleKey.Escape:
                                {
                                    cancelled = true;
                                }
                                break;
                            default:
                                if (activity_selection_menu.SearchEnabled)
                                {
                                    activity_selection_menu.Search(key);
                                }
                                else
                                {
                                    continue; // ignore other keys, no redraw
                                }break;

                        }

                        

                        ctx.UpdateTarget(BuildScreen());
                    }
                });
                menu.GoBack();
            });

        internal static UIMenu SelectFiles() => UIMenuController.Create(title: "Select Files"
            , show: (menu, ctx) => 
            {
                AnsiConsole.Clear();

                FileInfo[] fit_files = ctx.blackboard.Get<FileInfo[]>(Constants.GatheredFitFilesVar);

                MultiSelectionPrompt<FileInfo> selection = new MultiSelectionPrompt<FileInfo>()
                                                            .Title(menu.Title)
                                                            .AddChoices(fit_files)
                                                            .PageSize(10)
                                                            .WrapAround();

                selection.AddChoice(null!);
                selection.AddCancelResult((FileInfo)null!);


                selection.UseConverter(x => (x != null) ? x.FullName : "Back");

                List<FileInfo> choices = AnsiConsole.Prompt(selection);

                if (choices.Count > 0
                && !choices.Contains(null!))
                {
                    ctx.blackboard.Set(Constants.SelectedFitFilesVar, choices);
                    menu.Complete();
                }
                else
                {
                    menu.GoBack();
                }                       
            });

        internal static void GatherFiles(UIContext ctx)
        {
            List<FileInfo> choices = new List<FileInfo>();

            DirectoryInfo root = ctx.blackboard.Get<DirectoryInfo>(Constants.SelectedDirectoryRootVar);

            FileInfo[] fit_files = root.GetFiles("*.fit", SearchOption.TopDirectoryOnly);

            ctx.blackboard.Set(Constants.GatheredFitFilesVar, fit_files);
        }

        internal static UIMenu SelectDirectoryRoot() => UIMenuController.Create(title: Constants.SelectedDirectoryRootTitle
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                string selected_command = ctx.blackboard.Get<string>(Constants.SelectedCommandVar);

                DirectoryScope[] choices = null!;
                if(!string.IsNullOrEmpty(selected_command) 
                && selected_command == "Dump")
                {
                    choices = [ DirectoryScope.Original, DirectoryScope.Modified, DirectoryScope.Custom, DirectoryScope.Unknown ];
                }
                else if(!string.IsNullOrEmpty(selected_command)
                && selected_command == "Fix")
                {
                    choices = [DirectoryScope.Original, DirectoryScope.Custom, DirectoryScope.Unknown];
                }

                    DirectoryScope choice = AnsiConsole.Prompt(
                                new SelectionPrompt<DirectoryScope>()
                                    .Title(menu.Title)
                                    .AddCancelResult(DirectoryScope.Unknown)
                                    .AddChoices(choices)
                                    .UseConverter((scope) => (scope == DirectoryScope.Unknown) ? "Back" : scope.ToString())
                                    .DefaultValue(DirectoryScope.Original));

                DirectoryInfo selected_directory = null!;
                switch (choice)
                {
                    case DirectoryScope.Original:
                        {
                            selected_directory = GetLocalSubDir(DirectoryScope.Original, ctx.work_ctx);
                        }
                        break;
                    case DirectoryScope.Modified:
                        {
                            selected_directory = GetLocalSubDir(DirectoryScope.Modified, ctx.work_ctx);
                        }
                        break;
                    case DirectoryScope.Custom:
                        {
                            //
                            string path = AnsiConsole.Ask<string>("Please provide the custom fullpath:", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                            path = path.Trim('\"');
                            FileAttributes attributes = System.IO.File.GetAttributes(path);
                            if (attributes.HasFlag(FileAttributes.Directory))
                            { 
                                selected_directory = new DirectoryInfo(path);
                            }
                            else
                            {
                                selected_directory = new FileInfo(path).Directory!;
                            }
                        }
                        break;
                    default:
                        menu.GoBack();
                        return;
                }

                if (selected_directory != null)
                {
                    //UIMenu select_file_menu = UIMenuController.Create(title: "Select File", show: Menus.ShowSelectFileMenu);
                    //ctx.TransitionTo(select_file_menu);
                    ctx.blackboard.Set(Constants.SelectedDirectoryRootVar, selected_directory);
                    menu.Complete();
                }
                else
                {
                    menu.GoBack();
                }
            });

        internal static UIMenu PrintActivities() => UIMenuController.Create(title: "Print Activities"
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                AnsiConsole.WriteLine(menu.Title!);

                List<ActivitySummary> selected_activities = new List<ActivitySummary>(ctx.blackboard.Get<List<ActivitySummary>>(Constants.SelectedActivitiesVar));

                var table = new Table();

                table.ShowHeaders = true;

                // Add columns
                table.AddColumn("ID");
                table.AddColumn("Name");
                table.AddColumn("Start Date");
                table.AddColumn("Distance");
                table.AddColumn("Elapsed Time");

                // Add rows
                foreach(ActivitySummary summary in selected_activities)
                {
                    string start_date = System.DateTime.ParseExact(s: summary.StartDateLocal, format: StravaHelper.v1_datetime_pattern, provider: null).ToString("f");
                    string distance = CommonUtilities.GetDistanceInKm(summary.Distance);
                    string elapsed_time = CommonUtilities.GetTotalSecondsInDuration(summary.ElapsedTime);
                    table = table.AddRow(summary.Id.ToString(), summary.Name, start_date, distance, elapsed_time);
                }

                AnsiConsole.Write(table);

                var back_prompt = new SelectionPrompt<string>()
                                .AddChoices("Back");

                if (AnsiConsole.Prompt(back_prompt) == "Back")
                {
                    menu.GoBack();
                }
            });

        internal static UIMenu SelectActivities() => UIMenuController.Create(title: Constants.SelectActivitiesTitle
            , show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                ActivitySummary back_choice = new ActivitySummary()
                {
                    Id = -1
                };

                //List<string> activity_ids = new List<string>(ctx.blackboard.Get<List<string>>(Constants.GatheredActivityIDsVar));
                List<ActivitySummary> activities = new List<ActivitySummary>(ctx.blackboard.Get<List<ActivitySummary>>(Constants.GatheredActivitySummariesVar));
                activities.Add(back_choice);
                MultiSelectionPrompt<ActivitySummary> activity_menu_selection
                    = new MultiSelectionPrompt<ActivitySummary>()
                                .Title($"{menu.Title}\n  [[ ]] {"Activity ID",-16}\t{"Activity Name",-20}\t{"TimeCreated(Local)",-20}\t{"Distance",-16}{"Duration",-10}")
                                .AddChoices(activities)
                                .WrapAround()
                                .UseConverter((summary) =>
                                {
                                    if (summary == back_choice) return "Back";
                                    return $"{summary.Id, -16}\t{summary.Name,-20}\t{summary.StartDateLocal,-20}\t{CommonUtilities.GetDistanceInKm(summary.Distance), -16}{CommonUtilities.GetTotalSecondsInDuration(summary.ElapsedTime), -10}";
                                })
                                .AddCancelResult(new List<ActivitySummary>());

                List<ActivitySummary> choices = AnsiConsole.Prompt(activity_menu_selection);

                if (choices.Count > 0
                && !choices.Contains(back_choice))
                {
                    //lac.selected_activity_id = choice;
                    ctx.blackboard.Set(Constants.SelectedActivitiesVar, choices);
                    menu.Complete();
                }
                else
                {
                    menu.GoBack();
                }
            });

        internal static UIMenu SelectDateRange() => UIMenuController.Create(title: "Select Date Range",
            show: (menu, ctx) =>
            {
                AnsiConsole.Clear();
                AnsiConsole.MarkupLine(menu.Title!);
                CalendarRangePrompt calendar_prompt = new CalendarRangePrompt(System.DateTime.Now);
                calendar_prompt.AddCancelResult(DateRange.Empty);
                DateRange date_range = AnsiConsole.Prompt(calendar_prompt);
                if (date_range.Start != System.DateTime.MinValue
                    && date_range.End != System.DateTime.MinValue)
                {
                    ctx.blackboard.Set(Constants.DateRangeVar, date_range);
                    menu.Complete();
                }
                else
                {
                    menu.GoBack();
                }
            });
    
        internal static void GatherActivitiesByDateRange(UIContext ctx)
        {
            //List<string> choices = new List<string>();

            DateRange date_range = ctx.blackboard.Get<DateRange>(Constants.DateRangeVar);

            //DateTime dt = date_range.Start;
            //int days = (date_range.End - date_range.Start).Days;

            //for (int i = 0; i < Constants.LAST_ACTIVITIES_NUM; i++)
            //{
            //    int month = Random.Shared.Next(date_range.Start.Month, date_range.End.Month);
            //    int day_offset = Random.Shared.Next(0, days);

            //    dt = dt.AddDays(day_offset);

            //    choices.Add($"{dt.ToString()}");
            //}

            List<ActivitySummary> activities = StravaHelper.ListActivities(QueryType.DATE_RANGE
                , RangeStart: date_range.Start
                , RangeEnd: date_range.End).GetAwaiter().GetResult();
            //foreach (ActivitySummary act_sum in activities)
            //{
            //    choices.Add(act_sum.Id.ToString());
            //}

            //ctx.blackboard.Set(Constants.GatheredActivityIDsVar, choices);
            ctx.blackboard.Set(Constants.GatheredActivitySummariesVar, activities);
        }

        internal static void GatherActivitiesByLastCount(UIContext ctx)
        {
            //List<string> choices = new List<string>();

            //for (int i = 0; i < Constants.LAST_ACTIVITIES_NUM; i++)
            //{
            //    DateTime dt = DateTime.Now;
            //    dt = dt.AddDays(i);
            //    dt = dt.AddHours(Random.Shared.Next(-10, -1));
            //    choices.Add($"{dt.ToString()}");
            //}

            List<ActivitySummary> activities = StravaHelper.ListActivities(QueryType.LAST_COUNT, amount: Constants.LAST_ACTIVITIES_NUM).GetAwaiter().GetResult();
            //foreach (ActivitySummary act_sum in activities)
            //{
            //    choices.Add(act_sum.Id.ToString());
            //}

            //ctx.blackboard.Set(Constants.GatheredActivityIDsVar, choices);
            ctx.blackboard.Set(Constants.GatheredActivitySummariesVar, activities);
        }

        internal static UIMenu SelectQueryType() => UIMenuController.Create(Constants.SelectQueryTypeTitle
            ,show: (menu, ctx) =>
            {
                AnsiConsole.Clear();

                {
                    QueryType query_type = AnsiConsole.Prompt<QueryType>(new SelectionPrompt<QueryType>()
                                    .Title(menu.Title!)
                                    .AddCancelResult(QueryType.UNKNOWN)
                                    .UseConverter(x => ((x == QueryType.UNKNOWN) ? "Back" : x.ToString()))
                                    .AddChoices(new QueryType[] { QueryType.LAST_COUNT, QueryType.DATE_RANGE, QueryType.UNKNOWN }));

                    if(query_type == QueryType.UNKNOWN)
                    {
                        menu.GoBack();
                    }
                    else
                    {
                        ctx.blackboard.Set(Constants.QueryTypeVar, query_type);
                        menu.Complete();
                    }
                }
            });

        internal static void ShowMainMenu(this UIMenu menu, UIContext ctx)
        {
            AnsiConsole.Clear();

            string choice = AnsiConsole.Prompt(
                        new SelectionPrompt<string>()
                            .Title(menu.Title!)
                            .AddChoices("Fix", "Download", "Dump", "List", "Exit")
                            .AddCancelResult("Cancel"));

            switch (choice)
            {
                case "Fix":
                    {
                        ctx.blackboard.Set(Constants.SelectedCommandVar, "Fix");
                        UIMenu fix_remote_menu = new MenuFlowBuilder()
                            .Initial(Menus.SelectQueryType)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.QueryTypeVar) && ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) != QueryType.UNKNOWN
                                    , "No Query Type given or no valid Query Type returned.")
                            .If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.DATE_RANGE
                                , Menus.SelectDateRange)
                            .If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.LAST_COUNT
                                , Menus.GatherActivitiesByLastCount, Menus.GatherActivitiesByDateRange)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.GatheredActivitySummariesVar)
                                    && ctx.blackboard.Get<List<ActivitySummary>>(Constants.GatheredActivitySummariesVar).Count > 0
                                    , "No activities found")
                            .Then(Menus.SelectActivities)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.SelectedActivitiesVar)
                                    && ctx.blackboard.Get<List<ActivitySummary>>(Constants.SelectedActivitiesVar).Count > 0
                                    , "No activity selected")
                            .Then(Menus.DownloadActivities)
                            .Guard(ctx => (ctx.blackboard.HasKey(Constants.SelectedFitFilesVar)
                                            && ctx.blackboard.Get<List<DownloadedFit>>(Constants.SelectedFitFilesVar).Count > 0)
                                    && (ctx.blackboard.HasKey(Constants.AssociatedIDToIndexVar)
                                            && ctx.blackboard.Get<Dictionary<string, int>>(Constants.AssociatedIDToIndexVar).Count > 0)
                                    , "No activity downloaded")
                            .Then(Menus.FixFiles)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.FixedActivityIDsVar)
                                            && ctx.blackboard.Get<List<string>>(Constants.FixedActivityIDsVar).Count > 0
                                    , "No activity fixed")
                            .Then(Menus.UploadFiles)
                            .If(ctx => ctx.blackboard.Get<List<string>>(Constants.ErrorsVar).Count > 0
                            , Menus.ReportErrors)
                            .Build("Fix Remote Menu");

                        UIMenu fix_local_menu = new MenuFlowBuilder()
                            .Initial(Menus.SelectDirectoryRoot)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.SelectedDirectoryRootVar) && ctx.blackboard.Get<DirectoryInfo>(Constants.SelectedDirectoryRootVar) != null
                                    , "No valid directory root picked.")
                            .Run(Menus.GatherFiles)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.GatheredFitFilesVar) && ctx.blackboard.Get<FileInfo[]>(Constants.GatheredFitFilesVar).Length > 0
                                    , "No files found in the directory.")
                            .Then(Menus.SelectFiles)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.SelectedFitFilesVar) && ctx.blackboard.Get<List<FileInfo>>(Constants.SelectedFitFilesVar).Count > 0
                                    , "No files were selected.")
                            .Then(Menus.FixFiles)
                            .Build("Fix Local Menu");


                        UIMenu fix_menu_flow = new MenuFlowBuilder()
                            .Initial(Menus.SelectFixScope)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.FixScopeVar) && ctx.blackboard.Get<FixScope>(Constants.FixScopeVar) != FixScope.UNKNOWN
                                    , "No Fix Scope given or no valid Fix Scope returned.")
                            .If(ctx=>ctx.blackboard.Get<FixScope>(Constants.FixScopeVar) == FixScope.LOCAL
                                , () => fix_local_menu
                                , () => fix_remote_menu)
                            //.If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.DATE_RANGE
                            //    , Menus.SelectDateRange)
                            //.If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.LAST_COUNT
                            //    , Menus.GatherActivitiesByLastCount, Menus.GatherActivitiesByDateRange)
                            //.Guard(ctx => ctx.blackboard.HasKey(Constants.GatheredActivityIDsVar)
                            //        && ctx.blackboard.Get<List<string>>(Constants.GatheredActivityIDsVar).Count > 0
                            //        , "No activities found")
                            //.Then(Menus.SelectActivities)
                            //.Guard(ctx => ctx.blackboard.HasKey(Constants.SelectedActivitiesVar)
                            //        && ctx.blackboard.Get<List<string>>(Constants.SelectedActivitiesVar).Count > 0
                            //        , "No activity selected")
                            //.Then(Menus.DownloadActivities)
                            .Build("Fix Activity Menu");

                        ctx.TransitionTo(fix_menu_flow);

                    }
                    break;
                case "Download":
                    {
                        ctx.blackboard.Set(Constants.SelectedCommandVar, "Download");
                        UIMenu download_menu_flow = new MenuFlowBuilder()
                            .Initial(Menus.SelectQueryType)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.QueryTypeVar) && ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) != QueryType.UNKNOWN
                                    , "No Query Type given or no valid Query Type returned.")
                            .If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.DATE_RANGE
                                , Menus.SelectDateRange)
                            .If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.LAST_COUNT
                                , Menus.GatherActivitiesByLastCount, Menus.GatherActivitiesByDateRange)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.GatheredActivitySummariesVar)
                                    && ctx.blackboard.Get<List<ActivitySummary>>(Constants.GatheredActivitySummariesVar).Count > 0
                                    , "No activities found")
                            .Then(Menus.SelectActivities)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.SelectedActivitiesVar)
                                    && ctx.blackboard.Get<List<ActivitySummary>>(Constants.SelectedActivitiesVar).Count > 0
                                    , "No activity selected")
                            .Then(Menus.DownloadActivities)
                            .Guard(ctx => ctx.blackboard.Get<List<ActivitySummary>>(Constants.SelectedActivitiesVar).Count == ctx.blackboard.Get<List<DownloadedFit>>(Constants.SelectedDownloadedFitFilesVar).Count
                                    , "Some activities were not downloaded. Check the outputs", double_back:  true) //Asserting we downloaded everything. If it fails, we double back to SelecActivities, not Download.
                            .Build("Download Menu");

                        ctx.TransitionTo(download_menu_flow);
                    }
                    break;
                case "Dump":
                    {
                        ctx.blackboard.Set(Constants.SelectedCommandVar, "Dump");
                        UIMenu dump_menu = new MenuFlowBuilder()
                            .Initial(Menus.SelectDirectoryRoot)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.SelectedDirectoryRootVar) && ctx.blackboard.Get<DirectoryInfo>(Constants.SelectedDirectoryRootVar) != null
                                    , "No valid directory root picked.")
                            .Run(Menus.GatherFiles)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.GatheredFitFilesVar) && ctx.blackboard.Get<FileInfo[]>(Constants.GatheredFitFilesVar).Length > 0
                                    , "No valid directory root picked.")
                            .Then(Menus.SelectFiles)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.SelectedFitFilesVar) && ctx.blackboard.Get<List<FileInfo>>(Constants.SelectedFitFilesVar).Count > 0
                                    , "No valid directory root picked.")
                            .Then(Menus.PrintActivityFiles)
                            .Build("Dump Menu");
                        ctx.TransitionTo(dump_menu);
                    }
                    break;
                case "List":
                    {
                        ctx.blackboard.Set(Constants.SelectedCommandVar, "List");
                        UIMenu listing_menu_flow = new MenuFlowBuilder()
                            .Initial(Menus.SelectQueryType)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.QueryTypeVar) && ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) != QueryType.UNKNOWN
                                    , "No Query Type given or no valid Query Type returned.")
                            .If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.DATE_RANGE
                                , Menus.SelectDateRange)
                            //.If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.DATE_RANGE
                            //    , Menus.GatherActivitiesByDateRange)
                            .If(ctx => ctx.blackboard.Get<QueryType>(Constants.QueryTypeVar) == QueryType.LAST_COUNT
                                , Menus.GatherActivitiesByLastCount, Menus.GatherActivitiesByDateRange)
                            .Guard(ctx=> ctx.blackboard.HasKey(Constants.GatheredActivitySummariesVar)
                                    && ctx.blackboard.Get<List<ActivitySummary>>(Constants.GatheredActivitySummariesVar).Count > 0
                                    , "No activities found")
                            .Then(Menus.SelectActivities)
                            .Guard(ctx => ctx.blackboard.HasKey(Constants.SelectedActivitiesVar)
                                    && ctx.blackboard.Get<List<ActivitySummary>>(Constants.SelectedActivitiesVar).Count > 0
                                    , "No activity selected")
                            .Then(Menus.PrintActivities)
                            .Build("List Activities");

                        ctx.TransitionTo(listing_menu_flow);
                    }
                    break;
                case "Cancel":
                case "Exit":
                    {
                        menu.RequestExit = true;
                    }
                    break;
            }
        }
    }

    internal class UIMenuController
    {
        public UIContext ctx;
        
        public bool RequestExit;

        public static UIMenu Create(string? title = null
            , Action<UIMenu, UIContext, UIMenu>? update = null
            , Action<UIMenu, UIContext>? show = null 
            , Action<UIMenu, UIContext>? onEnter = null 
            , Action<UIMenu, UIContext>? onExit = null
            , UIMenu? parent = null)
        {
            UIMenu menu = new UIMenu()
            {
                Title = title,
                Update = update ?? UIMenu.Empty,
                Show = show ?? UIMenu.Empty,
                OnEnter = onEnter ?? UIMenu.Empty,
                OnExit = onExit ?? UIMenu.Empty,
                Parent = parent ?? null!
            };
            return menu;
        }

        public UIMenuController(UIContext _ctx)
        {
            ctx = _ctx;
            UIMenu main_menu = Create("Strava Tools", show: Menus.ShowMainMenu);
            ctx.TransitionTo(main_menu);
        }

        public void Show()
        {
            while (ctx.menu_queue.Count > 0)
            {
                MenuTransition mt = ctx.menu_queue.Dequeue();
                if(mt.Type == MenuTransitionType.FROM)
                {
                    UIMenu menu = ctx.menu_stack.Pop();
                    if(menu.Parent != null 
                        && menu.Parent.Update != null)
                    {
                        menu.Parent.Update(menu, ctx, menu.Parent);
                    }
                    menu.OnExit?.Invoke(menu, ctx);
                }
                else if (mt.Type == MenuTransitionType.TO)
                {
                    UIMenu menu = mt.Menu;
                    ctx.menu_stack.Push(menu);
                    if (menu.Parent != null
                        && menu.Parent.Update != null)
                    {
                        menu.Parent.Update(menu, ctx, menu.Parent);
                    }
                    menu.OnEnter?.Invoke(menu, ctx);
                }
            }

            UIMenu m = ctx.menu_stack.Peek();
            m.Show(m, ctx);

            if (m.RequestBacktrack)
            {
                ctx.TransitionFrom();
            }

            if (m.RequestExit)
            {
                ctx.TransitionFrom();
                RequestExit = m.RequestExit;
            }
        }
    }

    public class WorkContext
    {
        public System.DateTime timeCreated { get; set; } = System.DateTime.MinValue;

        public bool HelpOrVersion { get; set; }

        public DirectoryInfo localappdata_dir { get; set; } = null;

        public DirectoryInfo backup_dir { get; set; } = null;
        public DirectoryInfo original_backup_dir { get; set; } = null;
        public DirectoryInfo modified_backup_dir { get; set; } = null;

        public CancellationTokenSource CancellationTokenSource = new CancellationTokenSource();

        public CancellationToken Token { get { return CancellationTokenSource.Token; } }

        public string ClientID { get; set; } = null;
        public string ClientSecret { get; set; } = null;
    }

    internal class Program
    {
        static void Main(string[] args)
        {
            var today = System.DateTime.Now;
            WorkContext ctx = new WorkContext();

            ctx.localappdata_dir = ConfigurationUtilities.GetOrCreateLocalAppDataFolder("strava-tools");
            ctx.backup_dir = ConfigurationUtilities.GetOrCreateSubdir(ctx.localappdata_dir, "Backups");
            ctx.original_backup_dir = ConfigurationUtilities.GetOrCreateSubdir(ctx.backup_dir, "Original");
            ctx.modified_backup_dir = ConfigurationUtilities.GetOrCreateSubdir(ctx.backup_dir, "Modified");
            ConfigurationUtilities.GetOrCreateLog(ctx.localappdata_dir, "strava-tools_.log");

            StravaHelper.InitializeFilesAndDirectories(ctx.localappdata_dir);

            StravaHelper.LoadOrRefreshCookies().GetAwaiter().GetResult();

            UIContext glob_uctx = new UIContext();
            glob_uctx.work_ctx = ctx;
            UIMenuController ui = new UIMenuController(glob_uctx);

            while (!ui.RequestExit)
            {
                ui.Show();
            }
        }
    }
}
