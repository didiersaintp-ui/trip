{{/*
Expand the name of the chart.
*/}}
{{- define "fleet-service.name" -}}
{{- default .Chart.Name .Values.nameOverride | trunc 63 | trimSuffix "-" }}
{{- end }}

{{/*
Create a default fully qualified app name.
*/}}
{{- define "fleet-service.fullname" -}}
{{- if .Values.fullnameOverride }}
{{- .Values.fullnameOverride | trunc 63 | trimSuffix "-" }}
{{- else }}
{{- $name := default .Chart.Name .Values.nameOverride }}
{{- if contains $name .Release.Name }}
{{- .Release.Name | trunc 63 | trimSuffix "-" }}
{{- else }}
{{- printf "%s-%s" .Release.Name $name | trunc 63 | trimSuffix "-" }}
{{- end }}
{{- end }}
{{- end }}

{{/*
Create chart name and version as used by the chart label.
*/}}
{{- define "fleet-service.chart" -}}
{{- printf "%s-%s" .Chart.Name .Chart.Version | replace "+" "_" | trunc 63 | trimSuffix "-" }}
{{- end }}

{{/*
Common labels
*/}}
{{- define "fleet-service.labels" -}}
helm.sh/chart: {{ include "fleet-service.chart" . }}
{{ include "fleet-service.selectorLabels" . }}
{{- if .Chart.AppVersion }}
app.kubernetes.io/version: {{ .Chart.AppVersion | quote }}
{{- end }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
app.kubernetes.io/part-of: maas-platform
{{- end }}

{{/*
Selector labels
*/}}
{{- define "fleet-service.selectorLabels" -}}
app.kubernetes.io/name: {{ include "fleet-service.name" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end }}

{{/*
Create the name of the service account to use
*/}}
{{- define "fleet-service.serviceAccountName" -}}
{{- if .Values.serviceAccount.create }}
{{- default (include "fleet-service.fullname" .) .Values.serviceAccount.name }}
{{- else }}
{{- default "default" .Values.serviceAccount.name }}
{{- end }}
{{- end }}

{{/*
Database connection string
*/}}
{{- define "fleet-service.databaseConnectionString" -}}
Host={{ .Values.config.database.host }};Port={{ .Values.config.database.port }};Database={{ .Values.config.database.name }};Username={{ .Values.config.database.username }};Password={{ .Values.secrets.database.password }}
{{- end }}

{{/*
Redis connection string
*/}}
{{- define "fleet-service.redisConnectionString" -}}
{{ .Values.config.redis.host }}:{{ .Values.config.redis.port }},password={{ .Values.secrets.redis.password }}
{{- end }}
