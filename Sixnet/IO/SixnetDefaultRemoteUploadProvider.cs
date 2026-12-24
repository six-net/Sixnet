// "Company © 2025. All rights reserved."

using System.Threading.Tasks;

using Sixnet.Exceptions;
using Sixnet.Net.Http;

namespace Sixnet.IO
{
    public class SixnetDefaultRemoteUploadProvider : ISixnetUploadProvider
    {
        /// <summary>
        /// Upload file
        /// </summary>
        /// <param name="parameter"></param>
        /// <returns></returns>
        public SixnetUploadResult Upload(SixnetUploadParameter parameter)
        {
            var remoteUploadInfos = GetRemoteUploadInfos(parameter);
            return SixnetHttp.Upload(remoteUploadInfos.Item1, remoteUploadInfos.Item2, remoteUploadInfos.Item3);
        }

        /// <summary>
        /// Upload file
        /// </summary>
        /// <param name="parameter"></param>
        /// <returns></returns>
        public Task<SixnetUploadResult> UploadAsync(SixnetUploadParameter parameter)
        {
            var remoteUploadInfos = GetRemoteUploadInfos(parameter);
            return SixnetHttp.UploadAsync(remoteUploadInfos.Item1, remoteUploadInfos.Item2, remoteUploadInfos.Item3);
        }

        /// <summary>
        /// Store uploaded file
        /// </summary>
        /// <param name="parameter">Parameter</param>
        /// <returns></returns>
        public List<string> StoreUploadedFile(SixnetStoreUploadedFileParameter parameter)
        {
            SixnetThrower.ThrowArgNullIf(parameter == null, nameof(parameter));

            var uploadSetting = SixnetFileManager.GetFileSetting(parameter.FileObjectName);
            var remoteUploadSetting = uploadSetting.GetRemoteUploadSetting();
            return SixnetHttp.PostJson<List<string>>(remoteUploadSetting.GetStoreFileUrl(), parameter);
        }

        /// <summary>
        /// Store uploaded file
        /// </summary>
        /// <param name="parameter">Parameter</param>
        /// <returns></returns>
        public Task<List<string>> StoreUploadedFileAsync(SixnetStoreUploadedFileParameter parameter)
        {
            SixnetThrower.ThrowArgNullIf(parameter == null, nameof(parameter));

            var uploadSetting = SixnetFileManager.GetFileSetting(parameter.FileObjectName);
            var remoteUploadSetting = uploadSetting.GetRemoteUploadSetting();
            return SixnetHttp.PostJsonAsync<List<string>>(remoteUploadSetting.GetStoreFileUrl(), parameter);
        }

        /// <summary>
        /// Get remote upload infos
        /// </summary>
        /// <param name="parameter"></param>
        /// <returns></returns>
        (string, SixnetRemoteUploadParameter, Dictionary<string, string>) GetRemoteUploadInfos(SixnetUploadParameter parameter)
        {
            SixnetThrower.ThrowArgNullIf(parameter == null, nameof(parameter));
            SixnetThrower.ThrowArgNullIf(parameter.Setting == null, "Upload setting is null");
            SixnetThrower.ThrowArgNullIf(parameter.Files.IsNullOrEmpty(), "Files is null or empty");

            var remoteParameter = new SixnetRemoteUploadParameter()
            {
                Items = parameter.Files
            };
            var remoteUploadSetting = parameter.Setting.GetRemoteUploadSetting();
            parameter.Properties ??= [];
            var url = remoteUploadSetting.GetUploadUrl();
            return (url, remoteParameter, parameter.Properties);
        }
    }
}
