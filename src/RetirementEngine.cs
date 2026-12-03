using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace AltiumRevisionRetirement
{
    public static class Id
    {
        public static string Of(string value)
        {
            Guid result;
            if (!Guid.TryParse(value, out result) || result == Guid.Empty)
                throw new InvalidOperationException("Missing or invalid Altium identifier.");
            return result.ToString("D");
        }
        public static bool Same(string a, string b) { return Of(a) == Of(b); }
        public static string Native(string value) { return Of(value).ToUpperInvariant(); }
    }
    public sealed class Workspace
    {
        public string Guid, Url, UserGuid, Name;
        public string Key { get { return Id.Of(Guid) + "|" + Url.TrimEnd('/').ToLowerInvariant() + "|" + Id.Of(UserGuid); } }
    }
    public sealed class Revision
    {
        public string Guid, ItemGuid, Hrid, StateGuid, StateName;
        public bool CanUpdate, Released;
    }
    public sealed class Transition
    {
        public string Guid, DefinitionGuid, BeforeGuid, AfterGuid;
        public int PermissionType = -1;
        public PermissionList Permissions = new PermissionList();
    }
    public sealed class State
    {
        public string Guid, DefinitionGuid, Name;
    }
    public sealed class Item
    {
        public string Guid, Hrid, Name, Kind, DefinitionGuid, LatestGuid, FolderGuid, OwnerGuid;
        public WorkspacePermissions Permissions;
        public readonly List<Revision> Revisions = new List<Revision>();
        public readonly List<State> States = new List<State>();
        public readonly List<Transition> Transitions = new List<Transition>();
    }
    public sealed class Candidate
    {
        public Workspace Workspace;
        public string ItemGuid, RevisionGuid, ItemHrid, RevisionHrid, Name, Kind, LatestHrid;
        public string BeforeGuid, BeforeName, TargetGuid, TransitionGuid, Reason;
        public bool Selectable { get { return string.IsNullOrEmpty(Reason); } }
    }
    public sealed class Parent
    {
        public string WorkspaceGuid, RevisionGuid, Hrid, StateName;
    }
    public interface IGateway
    {
        Workspace ActiveWorkspace();
        IList<WorkspaceFolder> ReadFolders(Action<string> progress);
        IList<Item> ReadAll(IList<string> folderGuids, Action<string> progress);
        Item FindItemByRevisionId(string revisionId);
        Item ReadItem(string itemGuid);
        IList<Parent> ReadParents(string revisionGuid);
        void Transition(Candidate candidate, string note);
    }
    public interface IAudit: IDisposable
    {
        void Write(string eventName, Candidate candidate, string detail);
    }
    public sealed class Plan
    {
        internal readonly List<Candidate> Ordered = new List<Candidate>();
        internal readonly List<BlockedRevision> Blocked = new List<BlockedRevision>();
        public IList<Candidate> Candidates { get { return Ordered.AsReadOnly(); } }
        public IList<BlockedRevision> Skipped { get { return Blocked.AsReadOnly(); } }
    }
    public sealed class BlockedRevision
    {
        public Candidate Candidate { get; private set; }
        public string Reason { get; private set; }
        internal BlockedRevision(Candidate candidate, string reason) { Candidate=candidate; Reason=reason; }
    }
    public sealed class BatchResult
    {
        readonly int selectedCount;
        internal readonly List<BlockedRevision> Blocked;
        internal BatchResult(Plan plan)
        {
            Blocked=new List<BlockedRevision>(plan.Skipped);
            selectedCount=plan.Candidates.Count+Blocked.Count;
        }
        public IList<BlockedRevision> Skipped { get { return Blocked.AsReadOnly(); } }
        public int VerifiedCount { get; internal set; }
        public Candidate UnverifiedRevision { get; internal set; }
        public string StopReason { get; internal set; }
        public int NotAttemptedCount { get { return selectedCount-VerifiedCount-Blocked.Count-(UnverifiedRevision==null ? 0 : 1); } }
    }
    internal sealed class WorkspaceChangedException : InvalidOperationException
    {
        public WorkspaceChangedException() : base("The active workspace or user changed. Scan again.") { }
    }
    internal sealed class RevisionBlockedException : InvalidOperationException
    {
        public RevisionBlockedException(string reason) : base(reason) { }
    }
    // The adapter uses this only for an explicit failure record matching the submitted event.
    internal sealed class TransitionRejectedException : InvalidOperationException
    {
        public TransitionRejectedException(string reason) : base(reason) { }
    }
    public sealed class RetirementEngine
    {
        readonly IGateway gateway;
        public RetirementEngine(IGateway gateway) { this.gateway = gateway; }
        public static bool Obsolete(string name) { return string.Equals(name, "Obsolete", StringComparison.OrdinalIgnoreCase); }
        static void Validate(Item item)
        {
            Id.Of(item.Guid); Id.Of(item.DefinitionGuid); Id.Of(item.LatestGuid);
            if (item.Kind != "Component" && item.Kind != "Symbol" && item.Kind != "Footprint")
                throw new InvalidOperationException("This content type is not permitted.");
            if (item.Revisions.Count == 0 || item.Revisions.Select(r => Id.Of(r.Guid)).Distinct().Count() != item.Revisions.Count ||
                item.Revisions.Count(r => Id.Same(r.Guid, item.LatestGuid)) != 1 ||
                item.Revisions.Any(r => !Id.Same(r.ItemGuid, item.Guid)))
                throw new InvalidOperationException("The revision history is incomplete or inconsistent: " + item.Hrid);
            foreach (var r in item.Revisions) Id.Of(r.StateGuid);
        }
        public static Candidate Describe(Workspace workspace, Item item, Revision revision)
        {
            Validate(item);
            if (!item.Revisions.Contains(revision)) throw new InvalidOperationException("This revision does not belong to the item.");
            if (Id.Same(revision.Guid, item.LatestGuid) || Obsolete(revision.StateName)) return null;
            var c = new Candidate { Workspace=workspace, ItemGuid=Id.Of(item.Guid), RevisionGuid=Id.Of(revision.Guid),
                ItemHrid=item.Hrid, RevisionHrid=revision.Hrid, Name=item.Name, Kind=item.Kind,
                LatestHrid=item.Revisions.Single(r => Id.Same(r.Guid,item.LatestGuid)).Hrid, BeforeGuid=Id.Of(revision.StateGuid), BeforeName=revision.StateName };
            var targets = item.States.Where(s => Obsolete(s.Name) && Id.Same(s.DefinitionGuid,item.DefinitionGuid)).ToList();
            if (targets.Count != 1) c.Reason = "The Obsolete state is missing or ambiguous in this lifecycle";
            else
            {
                c.TargetGuid=Id.Of(targets[0].Guid);
                var routes=item.Transitions.Where(t => Id.Same(t.DefinitionGuid,item.DefinitionGuid) &&
                    Id.Same(t.BeforeGuid,revision.StateGuid) && Id.Same(t.AfterGuid,c.TargetGuid)).ToList();
                if (routes.Count != 1) c.Reason="The direct transition to Obsolete is missing or ambiguous";
                else
                {
                    c.TransitionGuid=Id.Of(routes[0].Guid);
                    c.Reason=WorkspacePermissionPolicy.Reason(workspace,item,revision,routes[0]);
                }
            }
            return c;
        }
        public IList<Candidate> Scan(Action<string> progress)
        { return Scan(new RevisionQuery(),progress); }
        public IList<Candidate> Scan(RevisionQuery query, Action<string> progress)
        {
            if(query==null) throw new ArgumentNullException("query");
            var workspace=gateway.ActiveWorkspace(); var key=workspace.Key;
            IList<Item> items;
            if(query.HasRevisionId)
            {
                progress("Finding Revision ID: "+query.RevisionId+" (full scan skipped)");
                CheckWorkspace(key);
                var item=gateway.FindItemByRevisionId(query.RevisionId);
                CheckWorkspace(key);
                if(item!=null && !item.Revisions.Any(r=>string.Equals(r.Hrid,query.RevisionId,StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("Altium returned an item that does not contain the requested Revision ID.");
                items=item!=null && query.Includes(item.FolderGuid) ? new[]{item} : new Item[0];
                progress(item==null ? "Revision ID not found; no full scan was started." : items.Count==0 ? "The matching item is outside the selected folders." : "Reading the full history of "+item.Hrid+"; full scan skipped.");
            }
            else items=gateway.ReadAll(query.FolderGuids,progress);
            CheckWorkspace(key);
            if(items.Any(i=>!query.Includes(i.FolderGuid)))
                throw new InvalidOperationException("Altium returned an item outside the selected folders.");
            if (items.Select(i => Id.Of(i.Guid)).Distinct().Count() != items.Count)
                throw new InvalidOperationException("The scan returned duplicate items.");
            var result=new List<Candidate>();
            foreach(var item in items)
                foreach(var revision in item.Revisions)
                { var c=Describe(workspace,item,revision); if(c!=null) result.Add(c); }
            return result.OrderBy(c=>c.Kind).ThenBy(c=>c.ItemHrid).ThenBy(c=>c.RevisionHrid).ToList();
        }
        internal void CheckWorkspace(string key)
        {
            if (gateway.ActiveWorkspace().Key != key)
                throw new WorkspaceChangedException();
        }
        T ReadForRevision<T>(Candidate expected, Func<T> read)
        {
            CheckWorkspace(expected.Workspace.Key);
            try { return read(); }
            catch(WorkspaceChangedException) { throw; }
            catch(InvalidOperationException error) { throw new RevisionBlockedException(PermissionDiagnostics.Sanitize(error.Message)); }
            catch(COMException error) { throw new RevisionBlockedException(PermissionDiagnostics.Summarize(error)); }
            finally { CheckWorkspace(expected.Workspace.Key); }
        }
        internal Candidate Refresh(Candidate expected, out Item item)
        {
            Item snapshot=null;
            var actual=ReadForRevision(expected,()=>
            {
                snapshot=gateway.ReadItem(expected.ItemGuid);
                if(snapshot==null || !Id.Same(snapshot.Guid,expected.ItemGuid))
                    throw new InvalidOperationException("Altium did not return the requested item.");
                Validate(snapshot);
                if(snapshot.Kind!=expected.Kind)
                    throw new InvalidOperationException("The item type changed since the scan.");
                var revision=snapshot.Revisions.SingleOrDefault(r=>Id.Same(r.Guid,expected.RevisionGuid));
                if(revision==null) throw new InvalidOperationException("The selected revision is unavailable.");
                if(Id.Same(revision.Guid,snapshot.LatestGuid)) throw new InvalidOperationException("This is now the latest revision and is protected.");
                if(Obsolete(revision.StateName)) throw new InvalidOperationException("This revision is already Obsolete.");
                var fresh=Describe(expected.Workspace,snapshot,revision);
                if(!fresh.Selectable) throw new InvalidOperationException(fresh.Reason);
                if(fresh.BeforeGuid!=expected.BeforeGuid || fresh.TargetGuid!=expected.TargetGuid || fresh.TransitionGuid!=expected.TransitionGuid)
                    throw new InvalidOperationException("The state or transition changed since the scan. Refresh the list.");
                return fresh;
            });
            item=snapshot;
            return actual;
        }
        IList<Parent> ActiveModelParents(Candidate candidate)
        {
            // A component's use in a design is not a prerequisite for retiring that component revision.
            if(candidate.Kind=="Component") return new Parent[0];
            return ReadForRevision(candidate,()=>
            {
                var parents=gateway.ReadParents(candidate.RevisionGuid);
                if(parents==null) throw new InvalidOperationException("Altium did not return the model dependencies.");
                foreach(var parent in parents)
                {
                    if(!Id.Same(parent.WorkspaceGuid,candidate.Workspace.Guid))
                        throw new InvalidOperationException("Model dependency in another workspace: "+parent.Hrid);
                    Id.Of(parent.RevisionGuid);
                    if(string.IsNullOrWhiteSpace(parent.StateName))
                        throw new InvalidOperationException("The model parent's lifecycle state is unknown: "+parent.Hrid);
                }
                return parents.Where(p=>!Obsolete(p.StateName)).ToList();
            });
        }
        public Plan Prepare(IEnumerable<Candidate> selection)
        {
            return Prepare(selection,message=>{});
        }
        public Plan Prepare(IEnumerable<Candidate> selection, Action<string> progress)
        {
            var selected=selection.ToList();
            if(selected.Count==0) throw new InvalidOperationException("Select at least one revision.");
            var key=selected[0].Workspace.Key;
            if(selected.Any(c=>c.Workspace.Key!=key) ||
                selected.Select(c=>Id.Of(c.RevisionGuid)).Distinct().Count()!=selected.Count)
                throw new InvalidOperationException("The selection spans multiple sessions or contains duplicate revisions.");
            CheckWorkspace(key);
            var eligible=new List<Candidate>();
            var reasons=new Dictionary<string,string>();
            foreach(var candidate in selected)
            {
                progress("Checking "+candidate.RevisionHrid);
                try
                {
                    if(!candidate.Selectable) throw new RevisionBlockedException(candidate.Reason);
                    Item snapshot;
                    eligible.Add(Refresh(candidate,out snapshot));
                }
                catch(RevisionBlockedException blocked) { reasons.Add(candidate.RevisionGuid,blocked.Message); }
            }
            var plan=new Plan();
            var byId=eligible.ToDictionary(c=>c.RevisionGuid);
            var visiting=new HashSet<string>();
            var checkedRevisions=new HashSet<string>();
            foreach(var candidate in eligible)
            {
                if(candidate.Kind!="Component") progress("Checking model dependencies for "+candidate.RevisionHrid);
                Visit(candidate,byId,visiting,checkedRevisions,reasons,plan);
            }
            CheckWorkspace(key);
            foreach(var candidate in selected)
            {
                string reason;
                if(reasons.TryGetValue(candidate.RevisionGuid,out reason)) plan.Blocked.Add(new BlockedRevision(candidate,reason));
            }
            return plan;
        }
        void Visit(Candidate candidate, Dictionary<string,Candidate> eligible, HashSet<string> visiting,
            HashSet<string> checkedRevisions, Dictionary<string,string> reasons, Plan plan)
        {
            var id=candidate.RevisionGuid;
            if(checkedRevisions.Contains(id)) return;
            if(!visiting.Add(id)) throw new RevisionBlockedException("A model dependency cycle involves "+candidate.RevisionHrid+".");
            try
            {
                foreach(var parent in ActiveModelParents(candidate))
                {
                    var parentId=Id.Of(parent.RevisionGuid);
                    Candidate prerequisite;
                    if(!eligible.TryGetValue(parentId,out prerequisite))
                    {
                        if(reasons.ContainsKey(parentId))
                            throw new RevisionBlockedException("Required parent revision "+parent.Hrid+" was skipped.");
                        throw new RevisionBlockedException("This model is still used by "+parent.Hrid+" ("+parent.StateName+"). Its parent must be Obsolete or eligible in this selection.");
                    }
                    Visit(prerequisite,eligible,visiting,checkedRevisions,reasons,plan);
                    if(reasons.ContainsKey(parentId))
                        throw new RevisionBlockedException("Required parent revision "+parent.Hrid+" was skipped.");
                }
                plan.Ordered.Add(candidate);
            }
            catch(RevisionBlockedException blocked) { reasons.Add(id,blocked.Message); }
            finally { visiting.Remove(id); checkedRevisions.Add(id); }
        }
        public BatchResult Execute(Plan plan, string note, IAudit audit, Func<bool> cancelled, Action<string> progress)
        {
            if(plan==null || plan.Ordered.Count==0 || string.IsNullOrWhiteSpace(note)) throw new InvalidOperationException("A plan and a change note are required.");
            var result=new BatchResult(plan);
            try
            {
                foreach(var block in plan.Skipped) audit.Write("skipped",block.Candidate,block.Reason);
                foreach(var expected in plan.Ordered)
                {
                    if(cancelled()) throw new OperationCanceledException("Stopped at your request.");
                    ApplyRevision(expected,note,audit,cancelled,result);
                    var skipped=result.Blocked.LastOrDefault();
                    progress(skipped!=null && skipped.Candidate.RevisionGuid==expected.RevisionGuid
                        ? "Skipped "+expected.RevisionHrid : expected.RevisionHrid+" → Obsolete ("+result.VerifiedCount+" verified)");
                }
            }
            catch(Exception error) { result.StopReason=PermissionDiagnostics.Sanitize(error.Message); }
            return result;
        }
        void ApplyRevision(Candidate expected, string note, IAudit audit, Func<bool> cancelled, BatchResult result)
        {
            Candidate actual;
            Item before;
            try
            {
                actual=Refresh(expected,out before);
                var parent=ActiveModelParents(actual).FirstOrDefault();
                if(parent!=null)
                    throw new RevisionBlockedException("This model is still used by "+parent.Hrid+" ("+parent.StateName+").");
                actual=Refresh(actual,out before);
            }
            catch(RevisionBlockedException blocked)
            {
                RecordSkip(result,audit,expected,blocked.Message);
                return;
            }
            if(cancelled()) throw new OperationCanceledException("Stopped at your request.");
            audit.Write("intent",actual,note);
            result.UnverifiedRevision=actual;
            try { gateway.Transition(actual,note); }
            catch(RevisionBlockedException blocked)
            {
                // The gateway's last eligibility check failed before making a native request.
                result.UnverifiedRevision=null;
                RecordSkip(result,audit,actual,blocked.Message);
                return;
            }
            catch(TransitionRejectedException rejected)
            {
                VerifyStates(before,actual,actual.BeforeGuid,audit);
                result.UnverifiedRevision=null;
                RecordSkip(result,audit,actual,rejected.Message);
                return;
            }
            catch(Exception error)
            {
                var reason=PermissionDiagnostics.Summarize(error);
                audit.Write("unknown-or-rejected",actual,reason);
                throw new InvalidOperationException("Check the native Altium timeline for "+actual.RevisionHrid+". "+reason,error);
            }
            VerifyStates(before,actual,actual.TargetGuid,audit);
            audit.Write("verified",actual,note);
            result.UnverifiedRevision=null;
            result.VerifiedCount++;
        }
        static void RecordSkip(BatchResult result, IAudit audit, Candidate candidate, string reason)
        {
            result.Blocked.Add(new BlockedRevision(candidate,reason));
            audit.Write("skipped",candidate,reason);
        }
        void VerifyStates(Item before, Candidate candidate, string expectedState, IAudit audit)
        {
            try
            {
                CheckWorkspace(candidate.Workspace.Key);
                var after=gateway.ReadItem(candidate.ItemGuid);
                CheckWorkspace(candidate.Workspace.Key);
                Validate(after);
                if(!Id.Same(before.Guid,after.Guid) || before.Kind!=after.Kind || Id.Same(after.LatestGuid,candidate.RevisionGuid))
                    throw new InvalidOperationException("The item, content type or protected latest revision changed during verification.");
                var returned=after.Revisions.ToDictionary(r=>Id.Of(r.Guid));
                foreach(var previous in before.Revisions)
                {
                    var id=Id.Of(previous.Guid);
                    var required=Id.Same(id,candidate.RevisionGuid) ? expectedState : previous.StateGuid;
                    Revision revision;
                    if(!returned.TryGetValue(id,out revision) || !Id.Same(revision.StateGuid,required))
                        throw new InvalidOperationException("Unexpected state after the request for "+previous.Hrid+".");
                    if(id==candidate.RevisionGuid && expectedState==candidate.TargetGuid && !Obsolete(revision.StateName))
                        throw new InvalidOperationException("Altium did not report the Obsolete state for "+candidate.RevisionHrid+".");
                }
            }
            catch(Exception error)
            {
                var reason=PermissionDiagnostics.Summarize(error);
                audit.Write("verification-failed",candidate,reason);
                throw new InvalidOperationException("The result for "+candidate.RevisionHrid+" could not be verified. "+reason,error);
            }
        }
    }
}
