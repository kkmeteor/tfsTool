# mcp-server - Node.js MCP 服务
# 基础镜像版本固定，Docker 会缓存层，避免重复拉取
FROM alpine:3.19 AS runtime
WORKDIR /app

# 安装 Node.js 和 npm
RUN apk add --no-cache nodejs npm

# 复制依赖文件
COPY mcp-server/package.json mcp-server/package-lock.json ./

# 安装依赖（使用淘宝 npm 镜像加速）
RUN npm ci --production --registry=https://registry.npmmirror.com

# 复制源代码
COPY mcp-server/tfs_health_mcp.js ./

# 环境变量
ENV MCP_TRANSPORT=httpStream
ENV MCP_PORT=8808
ENV API_BASE_URL=http://api-service:9000

# 暴露端口
EXPOSE 8808

# 启动 MCP 服务（HTTP Stream 模式）
CMD ["node", "tfs_health_mcp.js"]
