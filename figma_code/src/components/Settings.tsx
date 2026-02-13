import { useState } from 'react';
import { Server, Eye, Settings as SettingsIcon, X } from 'lucide-react';
import { BasicInfo } from './BasicInfo';
import { MonitorTargets } from './MonitorTargets';
import { AutoRecovery } from './AutoRecovery';

export function Settings() {
  const [activeTab, setActiveTab] = useState<'basic' | 'monitor' | 'recovery'>('basic');
  const [isOpen, setIsOpen] = useState(true);

  if (!isOpen) return null;

  const tabs = [
    { id: 'basic' as const, label: '기본 정보', icon: SettingsIcon },
    { id: 'monitor' as const, label: '감시 대상', icon: Eye },
    { id: 'recovery' as const, label: '자동 복구', icon: Server },
  ];

  return (
    <div className="fixed inset-0 bg-black/20 backdrop-blur-sm flex items-center justify-center p-4">
      <div className="bg-white rounded-xl shadow-2xl w-full max-w-md max-h-[80vh] overflow-hidden flex flex-col">
        {/* Header */}
        <div className="px-4 py-2.5 border-b border-slate-200 flex items-center justify-between bg-gradient-to-r from-blue-50 to-indigo-50">
          <h1 className="text-sm font-semibold text-slate-800">WinMonitor Agent 설정</h1>
          <button
            onClick={() => setIsOpen(false)}
            className="p-1 hover:bg-white/80 rounded-lg transition-colors"
          >
            <X className="w-3.5 h-3.5 text-slate-600" />
          </button>
        </div>

        {/* Tabs */}
        <div className="px-4 pt-2 border-b border-slate-200">
          <div className="flex gap-0.5">
            {tabs.map((tab) => {
              const Icon = tab.icon;
              return (
                <button
                  key={tab.id}
                  onClick={() => setActiveTab(tab.id)}
                  className={`flex items-center gap-1 px-2.5 py-1.5 rounded-t-lg text-xs font-medium transition-all ${
                    activeTab === tab.id
                      ? 'bg-white text-blue-600 shadow-sm'
                      : 'text-slate-600 hover:text-slate-800 hover:bg-slate-50'
                  }`}
                >
                  <Icon className="w-3 h-3" />
                  <span>{tab.label}</span>
                </button>
              );
            })}
          </div>
        </div>

        {/* Content */}
        <div className="flex-1 overflow-y-auto p-4">
          {activeTab === 'basic' && <BasicInfo />}
          {activeTab === 'monitor' && <MonitorTargets />}
          {activeTab === 'recovery' && <AutoRecovery />}
        </div>

        {/* Footer */}
        <div className="px-4 py-2.5 border-t border-slate-200 flex justify-end gap-2 bg-slate-50">
          <button
            onClick={() => setIsOpen(false)}
            className="px-3 py-1.5 rounded-lg text-xs text-slate-700 hover:bg-slate-200 transition-colors font-medium"
          >
            취소
          </button>
          <button className="px-3 py-1.5 rounded-lg text-xs bg-blue-600 text-white hover:bg-blue-700 transition-colors font-medium shadow-sm">
            저장
          </button>
        </div>
      </div>
    </div>
  );
}