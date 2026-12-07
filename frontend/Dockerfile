FROM node:24-alpine AS build

WORKDIR /app

COPY frontend/package*.json ./

RUN npm ci

COPY frontend/ .

COPY VERSION /VERSION

RUN npm run build -- --configuration production

FROM nginx:stable-alpine

COPY frontend/nginx.conf /etc/nginx/conf.d/default.conf

COPY THIRD_PARTY_NOTICES.md /usr/share/nginx/html/
COPY licenses/ /usr/share/nginx/html/licenses/

COPY --from=build /app/dist/flash-cards-fe/browser \
	/usr/share/nginx/html

EXPOSE 8080
