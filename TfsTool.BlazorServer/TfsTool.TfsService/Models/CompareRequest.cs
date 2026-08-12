using System;
using System.Collections.Generic;

namespace TfsTool.TfsService.Models
{
    public class CompareRequest
    {
        public string TfsUrl { get; set; }
        public string SourceProjectPath { get; set; }
        public string SourceProjectName { get; set; }
        public string TargetProjectPath { get; set; }
        public string TargetProjectName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class MergeCandidatesRequest
    {
        public string TfsUrl { get; set; }
        public string SourcePath { get; set; }
        public string TargetPath { get; set; }
    }

    public class ChangesetInfo
    {
        public string Id { get; set; }
        public string Submitter { get; set; }
        public string Date { get; set; }
        public string Description { get; set; }
        public string Reviewer { get; set; }
        public string StoryOrBugId { get; set; }
        public ChangesetMergeStatus MergeStatus { get; set; } = ChangesetMergeStatus.Pending;
    }

    public class CompareResult
    {
        public List<ChangesetInfo> Merged { get; set; } = new List<ChangesetInfo>();
        public List<ChangesetInfo> Unmerged { get; set; } = new List<ChangesetInfo>();
    }

    public class ProjectInfo
    {
        public string DisplayName { get; set; }
        public string Path { get; set; }
    }
}
