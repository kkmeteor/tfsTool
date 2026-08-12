# 使用 .NET 8.0 SDK 构建
# 基础镜像版本固定，Docker 会缓存层，避免重复拉取
FROM mcr.microsoft.com/dotnet/sdk:8.0-jammy AS build
WORKDIR /src

# 复制项目文件
COPY TfsTool.Core/TfsTool.Core.csproj TfsTool.Core/
COPY TfsTool.Web/TfsTool.Web.csproj TfsTool.Web/

# 还原依赖
RUN dotnet restore TfsTool.Web/TfsTool.Web.csproj

# 复制源代码
COPY TfsTool.Core/ TfsTool.Core/
COPY TfsTool.Web/ TfsTool.Web/

# 构建并发布
WORKDIR /src/TfsTool.Web
RUN dotnet publish -c Release -o /app/publish

# 使用运行时镜像
FROM mcr.microsoft.com/dotnet/aspnet:8.0-jammy AS runtime
WORKDIR /app

# 复制发布文件
COPY --from=build /app/publish .

# 暴露端口
EXPOSE 5000

# 设置环境变量
ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production

# 启动应用
ENTRYPOINT ["dotnet", "TfsTool.Web.dll"]
