# TfsTool.TfsService - .NET Framework 4.7.2 Windows 容器
# 注意：此镜像只能在 Windows Docker 宿主机上运行
FROM mcr.microsoft.com/dotnet/framework/sdk:4.7.2 AS build
WORKDIR /src

# 复制项目文件
COPY TfsTool.TfsService/TfsTool.TfsService.csproj TfsTool.TfsService/

# 还原依赖
RUN dotnet restore TfsTool.TfsService/TfsTool.TfsService.csproj

# 复制源代码
COPY TfsTool.TfsService/ TfsTool.TfsService/

# 构建并发布
WORKDIR /src/TfsTool.TfsService
RUN dotnet publish -c Release -o /app/publish

# 使用运行时镜像
FROM mcr.microsoft.com/dotnet/framework/runtime:4.7.2 AS runtime
WORKDIR /app

# 复制发布文件
COPY --from=build /app/publish .

# 暴露端口
EXPOSE 9001

# 启动应用（控制台模式）
ENTRYPOINT ["TfsTool.TfsService.exe"]
