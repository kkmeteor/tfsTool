using Microsoft.TeamFoundation.Client;
using Microsoft.TeamFoundation.VersionControl.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using TfsTool.TfsService.Models;

namespace TfsTool.TfsService.Services
{
    public class TfsComparisonService
    {
        /// <summary>
        /// 比较两个项目之间的变更集
        /// </summary>
        public CompareResult CompareChangesets(
            string tfsUrl,
            string sourceProjectPath,
            string sourceProjectName,
            string targetProjectPath,
            string targetProjectName,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            var result = new CompareResult();

            var tpc = TfsConnectionFactory.Create(tfsUrl);
            var vcs = tpc.GetService<VersionControlServer>();

            var sourceChangesets = GetRecentChangesets(vcs, sourceProjectPath, startDate, endDate);
            var targetComments = GetProjectComments(vcs, targetProjectPath, startDate, endDate);
            var targetChangesets = GetRecentChangesets(vcs, targetProjectPath, startDate, endDate);
            var targetIds = new HashSet<string>(targetChangesets.Select(x => x.ChangesetId.ToString()));

            foreach (var cs in sourceChangesets)
            {
                var csId = cs.ChangesetId.ToString();
                bool containsCurrentId = targetComments.Any(c => c.Contains(csId));
                bool containsAnyTargetId = targetIds.Any(id => cs.Comment?.Contains(id) == true);
                bool checkinNoteMerged = IsMergedByCheckinNote(cs.CheckinNote, sourceProjectName);
                bool isMerged = containsCurrentId || containsAnyTargetId || checkinNoteMerged;

                var info = new ChangesetInfo
                {
                    Id = csId,
                    Submitter = cs.OwnerDisplayName,
                    Date = cs.CreationDate.ToString("yyyy-MM-dd HH:mm"),
                    Description = cs.Comment ?? "",
                    Reviewer = cs.CheckinNote?.Values?.Length > 0 ? cs.CheckinNote.Values[0]?.Value ?? "" : "",
                    StoryOrBugId = cs.CheckinNote?.Values?.Length > 1 ? cs.CheckinNote.Values[1]?.Value ?? "" : ""
                };

                if (isMerged)
                    result.Merged.Add(info);
                else
                    result.Unmerged.Add(info);
            }

            return result;
        }

        private List<Changeset> GetRecentChangesets(VersionControlServer vcs, string path, DateTime? start, DateTime? end)
        {
            var fromDate = start ?? DateTime.Now.AddMonths(-6);
            var toDate = end ?? DateTime.Now;

            var history = vcs.QueryHistory(
                path,
                VersionSpec.Latest,
                0,
                RecursionType.Full,
                null,
                new DateVersionSpec(fromDate),
                new DateVersionSpec(toDate),
                int.MaxValue,
                true,
                false
            );

            var result = history?.Cast<Changeset>().ToList() ?? new List<Changeset>();
            return result;
        }

        private List<string> GetProjectComments(VersionControlServer vcs, string path, DateTime? start, DateTime? end)
        {
            return GetRecentChangesets(vcs, path, start, end)
                .Where(c => !string.IsNullOrEmpty(c.Comment))
                .Select(c => c.Comment)
                .ToList();
        }

        private bool IsMergedByCheckinNote(CheckinNote checkinNote, string sourceProjectName)
        {
            if (checkinNote?.Values == null || checkinNote.Values.Length == 0)
                return false;

            string sourceChangesetId = null;
            string sourceBranch = null;

            foreach (var note in checkinNote.Values)
            {
                if (note?.Name == "Source Changeset ID")
                    sourceChangesetId = note.Value;
                else if (note?.Name == "Source Branch")
                    sourceBranch = note.Value;
            }

            if (string.IsNullOrEmpty(sourceChangesetId) || string.IsNullOrEmpty(sourceBranch))
                return false;

            if (!int.TryParse(sourceChangesetId, out _))
                return false;

            if (sourceChangesetId.Length != 5)
                return false;

            return sourceBranch.ToLower() == sourceProjectName.ToLower();
        }

        /// <summary>
        /// 从配置字符串加载项目列表
        /// </summary>
        public List<ProjectInfo> LoadProjectsFromConfig(string projectsConfig)
        {
            var projects = new List<ProjectInfo>();
            if (string.IsNullOrEmpty(projectsConfig)) return projects;

            foreach (var project in projectsConfig.Split(';'))
            {
                var parts = project.Split('|');
                if (parts.Length == 2)
                {
                    projects.Add(new ProjectInfo
                    {
                        DisplayName = parts[0].Trim(),
                        Path = parts[1].Trim()
                    });
                }
            }
            return projects;
        }
    }
}
