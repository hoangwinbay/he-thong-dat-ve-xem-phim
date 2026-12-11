FROM node:22-alpine
WORKDIR /app
COPY package*.json ./
RUN npm ci --omit=dev
COPY protos ./protos
COPY server.js ./
ENV HOST=0.0.0.0 \
    PORT=5087 \
    GRPC_PORT=6087
EXPOSE 5087 6087
CMD ["node", "server.js"]
