FROM node:22-alpine
WORKDIR /app
COPY package*.json ./
RUN npm ci --omit=dev
COPY protos ./protos
COPY server.js ./
ENV HOST=0.0.0.0 \
    PORT=5089 \
    GRPC_PORT=6089
EXPOSE 5089 6089
CMD ["node", "server.js"]
