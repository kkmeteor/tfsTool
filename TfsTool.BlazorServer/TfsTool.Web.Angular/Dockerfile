# Stage 1: Build
# 使用 node:20-alpine（Angular CLI 要求 Node.js 20.19+）
# 基础镜像版本固定，Docker 会缓存层，避免重复拉取
FROM node:20-alpine AS build
WORKDIR /app

COPY TfsTool.Web.Angular/package.json TfsTool.Web.Angular/package-lock.json ./
RUN npm ci --registry=https://registry.npmmirror.com
COPY TfsTool.Web.Angular/ .
RUN npx ng build --configuration=production

# Stage 2: Serve with Nginx（支持 API 反向代理）
FROM nginx:alpine
COPY --from=build /app/dist/tfs-web/browser /usr/share/nginx/html
COPY TfsTool.Web.Angular/nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
