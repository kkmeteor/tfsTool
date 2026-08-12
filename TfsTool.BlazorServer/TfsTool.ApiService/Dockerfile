# TfsTool.ApiService - .NET 8 容器化 API
# 基础镜像版本固定，Docker 会缓存层，避免重复拉取
FROM mcr.microsoft.com/dotnet/sdk:8.0-jammy AS build
WORKDIR /src

# 复制项目文件
COPY TfsTool.Core/TfsTool.Core.csproj TfsTool.Core/
COPY TfsTool.ApiService/TfsTool.ApiService.csproj TfsTool.ApiService/

# 还原依赖
RUN dotnet restore TfsTool.ApiService/TfsTool.ApiService.csproj

# 复制源代码
COPY TfsTool.Core/ TfsTool.Core/
COPY TfsTool.ApiService/ TfsTool.ApiService/

# 构建并发布
WORKDIR /src/TfsTool.ApiService
RUN dotnet publish -c Release -o /app/publish

# 使用运行时镜像
FROM mcr.microsoft.com/dotnet/aspnet:8.0-jammy AS runtime
WORKDIR /app

# 复制发布文件
COPY --from=build /app/publish .

# 创建数据目录
RUN mkdir -p /app/Data

# 暴露端口
EXPOSE 9000

# 设置环境变量
ENV ASPNETCORE_URLS=http://+:9000
ENV ASPNETCORE_ENVIRONMENT=Production
ENV TfsServiceUrl=http://tfs-service:9001/
ENV ChangesetStatusDbPath=/app/Data/ChangesetStatus.db

# 启动应用
ENTRYPOINT ["dotnet", "TfsTool.ApiService.dll"]
