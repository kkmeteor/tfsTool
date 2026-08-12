using Microsoft.TeamFoundation.Client;
using System;
using System.Net;

namespace TfsTool.TfsService.Services
{
    /// <summary>
    /// TFS 连接工厂，提供带预置凭证的 TFS 连接。
    /// 凭证从 credentials.json 读取（DPAPI 加密存储）。
    /// </summary>
    internal static class TfsConnectionFactory
    {
        /// <summary>
        /// 使用预置凭证创建 TFS 项目集合连接
        /// </summary>
        /// <param name="tfsUrl">TFS 服务器 URL</param>
        /// <returns>已认证的 TfsTeamProjectCollection 实例</returns>
        internal static TfsTeamProjectCollection Create(string tfsUrl)
        {
            var username = CredentialManager.GetUsername();
            var password = CredentialManager.GetPassword();
            var credentials = new NetworkCredential(username, password);
            var tpc = new TfsTeamProjectCollection(new Uri(tfsUrl), credentials);
            tpc.EnsureAuthenticated();
            return tpc;
        }
    }
}
