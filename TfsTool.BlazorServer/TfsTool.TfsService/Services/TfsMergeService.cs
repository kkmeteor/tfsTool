using Microsoft.TeamFoundation.Client;
using Microsoft.TeamFoundation.VersionControl.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using TfsTool.TfsService.Models;

namespace TfsTool.TfsService.Services
{
    public class TfsMergeService
    {
        /// <summary>
        /// 获取合并候选项
        /// </summary>
        public List<MergeCandidate> GetMergeCandidates(string tfsUrl, string sourcePath, string targetPath)
        {
            var tpc = TfsConnectionFactory.Create(tfsUrl);
            var vcs = tpc.GetService<VersionControlServer>();

            return vcs.GetMergeCandidates(sourcePath, targetPath, RecursionType.Full).ToList();
        }

        /// <summary>
        /// 获取合并候选项信息列表
        /// </summary>
        public List<ChangesetInfo> GetMergeCandidateInfos(string tfsUrl, string sourcePath, string targetPath)
        {
            var candidates = GetMergeCandidates(tfsUrl, sourcePath, targetPath);

            return candidates.Select(x => x.Changeset).Select(cs => new ChangesetInfo
            {
                Id = cs.ChangesetId.ToString(),
                Submitter = cs.OwnerDisplayName,
                Date = cs.CreationDate.ToString("yyyy-MM-dd HH:mm"),
                Description = cs.Comment ?? "",
                Reviewer = cs.CheckinNote?.Values?.Length > 0 ? cs.CheckinNote.Values[0]?.Value ?? "" : "",
                StoryOrBugId = cs.CheckinNote?.Values?.Length > 1 ? cs.CheckinNote.Values[1]?.Value ?? "" : ""
            }).OrderByDescending(x => x.Date).ToList();
        }
    }
}
