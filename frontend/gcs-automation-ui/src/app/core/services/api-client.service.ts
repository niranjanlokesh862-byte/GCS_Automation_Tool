import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  ApiHealthResponse,
  BackupSummary,
  CreateUpdateJobRequest,
  EvidenceIndexItem,
  JapanWorkflowStatus,
  JobDocumentsOverview,
  JobReportPackage,
  PendingApproval,
  PreCheckSummary,
  RuleGroupRecordDto,
  RuleGroupResyncSummary,
  StudioSessionStatus,
  StudioUrlValidationResult,
  SubformatRecordDto,
  SubformatResyncSummary,
  TicketAnalysisSummary,
  TrackerWorkbookSchema,
  UpdateJobSummary,
  UploadedDocumentSummary,
  WorkflowConfigurationItem,
  WorksheetPreview,
} from '../models/workflow.models';

@Injectable({ providedIn: 'root' })
export class ApiClientService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = '/api';

  getHealth(): Observable<ApiHealthResponse> {
    return this.http.get<ApiHealthResponse>(`${this.apiBaseUrl}/health`);
  }

  listJobs(take = 50): Observable<UpdateJobSummary[]> {
    return this.http.get<UpdateJobSummary[]>(`${this.apiBaseUrl}/updatejobs?take=${take}`);
  }

  createJob(request: CreateUpdateJobRequest): Observable<UpdateJobSummary> {
    return this.http.post<UpdateJobSummary>(`${this.apiBaseUrl}/updatejobs`, request);
  }

  getJobDocuments(jobId: string): Observable<JobDocumentsOverview> {
    return this.http.get<JobDocumentsOverview>(`${this.apiBaseUrl}/jobs/${jobId}/documents`);
  }

  uploadTickets(jobId: string, files: File[]): Observable<UploadedDocumentSummary[]> {
    const formData = new FormData();
    for (const file of files) {
      formData.append('files', file, file.name);
    }
    return this.http.post<UploadedDocumentSummary[]>(`${this.apiBaseUrl}/jobs/${jobId}/documents/tickets`, formData);
  }

  uploadTracker(jobId: string, file: File): Observable<TrackerWorkbookSchema> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.http.post<TrackerWorkbookSchema>(`${this.apiBaseUrl}/jobs/${jobId}/documents/tracker`, formData);
  }

  uploadRegionInstructions(jobId: string, file: File): Observable<UploadedDocumentSummary> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.http.post<UploadedDocumentSummary>(
      `${this.apiBaseUrl}/jobs/${jobId}/documents/region-instructions`,
      formData,
    );
  }

  previewTrackerWorksheet(jobId: string, worksheetName?: string, maxRows = 100): Observable<WorksheetPreview> {
    const params = new URLSearchParams();
    params.set('maxRows', String(maxRows));
    if (worksheetName) {
      params.set('worksheet', worksheetName);
    }
    return this.http.get<WorksheetPreview>(`${this.apiBaseUrl}/jobs/${jobId}/tracker/preview?${params.toString()}`);
  }

  getTrackerDownloadUrl(jobId: string, originalCopy: boolean): string {
    return `${this.apiBaseUrl}/jobs/${jobId}/tracker/${originalCopy ? 'download-original' : 'download-working'}`;
  }

  analyzeTickets(jobId: string): Observable<TicketAnalysisSummary> {
    return this.http.post<TicketAnalysisSummary>(`${this.apiBaseUrl}/jobs/${jobId}/tickets/analyze`, {});
  }

  getTicketFields(jobId: string): Observable<TicketAnalysisSummary> {
    return this.http.get<TicketAnalysisSummary>(`${this.apiBaseUrl}/jobs/${jobId}/tickets/fields`);
  }

  confirmTicketFields(
    jobId: string,
    customerClassification: string,
    confirmations: Array<{ fieldId: string; confirmedValue: string }>,
  ): Observable<TicketAnalysisSummary> {
    return this.http.post<TicketAnalysisSummary>(`${this.apiBaseUrl}/jobs/${jobId}/tickets/confirm`, {
      customerClassification,
      confirmations,
    });
  }

  getStudioSessionStatus(jobId: string): Observable<StudioSessionStatus> {
    return this.http.get<StudioSessionStatus>(`${this.apiBaseUrl}/jobs/${jobId}/studio-connection/status`);
  }

  validateStudioUrl(jobId: string, studioUrl: string): Observable<StudioUrlValidationResult> {
    return this.http.post<StudioUrlValidationResult>(
      `${this.apiBaseUrl}/jobs/${jobId}/studio-connection/validate-url`,
      { studioUrl },
    );
  }

  connectStudio(
    jobId: string,
    studioUrl: string,
    username: string,
    password: string,
  ): Observable<StudioSessionStatus> {
    return this.http.post<StudioSessionStatus>(
      `${this.apiBaseUrl}/jobs/${jobId}/studio-connection/connect`,
      { studioUrl, username, password },
    );
  }

  confirmStudioMfa(jobId: string, remarks?: string): Observable<StudioSessionStatus> {
    return this.http.post<StudioSessionStatus>(
      `${this.apiBaseUrl}/jobs/${jobId}/studio-connection/confirm-mfa`,
      { remarks },
    );
  }

  disconnectStudio(jobId: string, reason?: string): Observable<StudioSessionStatus> {
    return this.http.post<StudioSessionStatus>(
      `${this.apiBaseUrl}/jobs/${jobId}/studio-connection/disconnect`,
      { reason },
    );
  }

  getPreCheckSummary(jobId: string): Observable<PreCheckSummary> {
    return this.http.get<PreCheckSummary>(`${this.apiBaseUrl}/jobs/${jobId}/pre-check/summary`);
  }

  confirmRegions(
    jobId: string,
    overrides: Array<{ regionDiscoveryId: string; category: string; confirm: boolean }>,
    remarks?: string,
  ): Observable<PreCheckSummary> {
    return this.http.post<PreCheckSummary>(`${this.apiBaseUrl}/jobs/${jobId}/pre-check/regions/confirm`, {
      overrides,
      remarks,
    });
  }

  decidePreCheckApproval(
    jobId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    remarks?: string,
  ): Observable<PreCheckSummary> {
    return this.http.post<PreCheckSummary>(`${this.apiBaseUrl}/jobs/${jobId}/pre-check/approve`, {
      decision,
      remarks,
    });
  }

  getBackupSummary(jobId: string): Observable<BackupSummary> {
    return this.http.get<BackupSummary>(`${this.apiBaseUrl}/jobs/${jobId}/backups`);
  }

  confirmBackupCompletion(
    jobId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    remarks?: string,
  ): Observable<BackupSummary> {
    return this.http.post<BackupSummary>(`${this.apiBaseUrl}/jobs/${jobId}/backups/confirm`, {
      decision,
      remarks,
    });
  }

  getSubformatSummary(jobId: string): Observable<SubformatResyncSummary> {
    return this.http.get<SubformatResyncSummary>(`${this.apiBaseUrl}/jobs/${jobId}/subformat-resync`);
  }

  initializeSubformatQueue(jobId: string): Observable<SubformatResyncSummary> {
    return this.http.post<SubformatResyncSummary>(`${this.apiBaseUrl}/jobs/${jobId}/subformat-resync/initialize`, {});
  }

  decideForceResync(
    jobId: string,
    subformatRecordId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    remarks?: string,
  ): Observable<SubformatRecordDto> {
    return this.http.post<SubformatRecordDto>(
      `${this.apiBaseUrl}/jobs/${jobId}/subformat-resync/force-resync/decide`,
      { subformatRecordId, decision, remarks },
    );
  }

  continueSubformatCheckpoint(
    jobId: string,
    approvalId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    remarks?: string,
  ): Observable<SubformatResyncSummary> {
    return this.http.post<SubformatResyncSummary>(
      `${this.apiBaseUrl}/jobs/${jobId}/subformat-resync/continue`,
      { approvalId, decision, remarks },
    );
  }

  getRuleGroupSummary(jobId: string): Observable<RuleGroupResyncSummary> {
    return this.http.get<RuleGroupResyncSummary>(`${this.apiBaseUrl}/jobs/${jobId}/rule-group-resync`);
  }

  initializeRuleGroupQueue(jobId: string): Observable<RuleGroupResyncSummary> {
    return this.http.post<RuleGroupResyncSummary>(`${this.apiBaseUrl}/jobs/${jobId}/rule-group-resync/initialize`, {});
  }

  decideRuleGroupForceResync(
    jobId: string,
    ruleGroupRecordId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    remarks?: string,
  ): Observable<RuleGroupRecordDto> {
    return this.http.post<RuleGroupRecordDto>(
      `${this.apiBaseUrl}/jobs/${jobId}/rule-group-resync/force-resync/decide`,
      { ruleGroupRecordId, decision, remarks },
    );
  }

  continueRuleGroupRegion(
    jobId: string,
    approvalId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    remarks?: string,
  ): Observable<RuleGroupResyncSummary> {
    return this.http.post<RuleGroupResyncSummary>(
      `${this.apiBaseUrl}/jobs/${jobId}/rule-group-resync/continue-region`,
      { approvalId, decision, remarks },
    );
  }

  getJapanStatus(jobId: string): Observable<JapanWorkflowStatus> {
    return this.http.get<JapanWorkflowStatus>(`${this.apiBaseUrl}/jobs/${jobId}/japan`);
  }

  submitJapanInstruction(
    jobId: string,
    explicitInstructions: string,
    includesDestructiveCleanup: boolean,
    verifiedBackupConfirmed: boolean,
    studioPermissionConfirmed: boolean,
  ): Observable<JapanWorkflowStatus> {
    return this.http.post<JapanWorkflowStatus>(`${this.apiBaseUrl}/jobs/${jobId}/japan/submit-instruction`, {
      explicitInstructions,
      includesDestructiveCleanup,
      verifiedBackupConfirmed,
      studioPermissionConfirmed,
    });
  }

  decideJapanWorkflow(
    jobId: string,
    approvalId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    leaveAsNotProcessed: boolean,
    hasVerifiedBackup: boolean,
    isPermittedByCompanyPolicyAndStudio: boolean,
    remarks?: string,
  ): Observable<JapanWorkflowStatus> {
    return this.http.post<JapanWorkflowStatus>(`${this.apiBaseUrl}/jobs/${jobId}/japan/decide`, {
      approvalId,
      decision,
      leaveAsNotProcessed,
      hasVerifiedBackup,
      isPermittedByCompanyPolicyAndStudio,
      remarks,
    });
  }

  listPendingApprovals(jobId?: string): Observable<PendingApproval[]> {
    const query = jobId ? `?updateJobId=${encodeURIComponent(jobId)}` : '';
    return this.http.get<PendingApproval[]>(`${this.apiBaseUrl}/approvals/pending${query}`);
  }

  listApprovalHistory(jobId?: string): Observable<PendingApproval[]> {
    const query = jobId ? `?updateJobId=${encodeURIComponent(jobId)}` : '';
    return this.http.get<PendingApproval[]>(`${this.apiBaseUrl}/approvals/history${query}`);
  }

  decideApproval(
    approvalId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    employeeRemarks?: string,
  ): Observable<PendingApproval> {
    return this.http.post<PendingApproval>(`${this.apiBaseUrl}/approvals/${approvalId}/decide`, {
      decision,
      employeeRemarks,
    });
  }

  listEvidence(jobId: string): Observable<EvidenceIndexItem[]> {
    return this.http.get<EvidenceIndexItem[]>(`${this.apiBaseUrl}/jobs/${jobId}/evidence`);
  }

  getEvidenceFileUrl(jobId: string, evidenceId: string): string {
    return `${this.apiBaseUrl}/jobs/${jobId}/evidence/${evidenceId}/file`;
  }

  getReportPackage(jobId: string): Observable<JobReportPackage> {
    return this.http.get<JobReportPackage>(`${this.apiBaseUrl}/jobs/${jobId}/reports/package`);
  }

  finalizeTracker(jobId: string): Observable<{ completedTrackerPath: string }> {
    return this.http.post<{ completedTrackerPath: string }>(`${this.apiBaseUrl}/jobs/${jobId}/reports/finalize-tracker`, {});
  }

  finalApproveJob(
    jobId: string,
    decision: 'Approved' | 'Declined' | 'Paused',
    remarks?: string,
  ): Observable<JobReportPackage> {
    return this.http.post<JobReportPackage>(`${this.apiBaseUrl}/jobs/${jobId}/reports/final-approve`, {
      decision,
      remarks,
    });
  }

  getAuditCsvUrl(jobId: string): string {
    return `${this.apiBaseUrl}/jobs/${jobId}/reports/audit-export`;
  }

  listConfigurations(category?: string): Observable<WorkflowConfigurationItem[]> {
    const query = category ? `?category=${encodeURIComponent(category)}` : '';
    return this.http.get<WorkflowConfigurationItem[]>(`${this.apiBaseUrl}/configurations${query}`);
  }

  upsertConfiguration(payload: {
    category: string;
    configKey: string;
    configValueJson: string;
    description?: string;
    isActive: boolean;
  }): Observable<WorkflowConfigurationItem> {
    return this.http.put<WorkflowConfigurationItem>(`${this.apiBaseUrl}/configurations`, payload);
  }
}
