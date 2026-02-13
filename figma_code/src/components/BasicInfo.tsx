import { Server, Globe, Key, Activity } from 'lucide-react';
import { InputField } from './InputField';

export function BasicInfo() {
  return (
    <div className="space-y-3">
      {/* Agent Section */}
      <section className="bg-gradient-to-br from-blue-50 to-indigo-50 rounded-lg p-3 border border-blue-100">
        <div className="flex items-center gap-1.5 mb-2">
          <div className="p-1 bg-blue-100 rounded">
            <Activity className="w-3 h-3 text-blue-600" />
          </div>
          <h2 className="text-xs font-semibold text-slate-800">에이전트 식별</h2>
        </div>

        <div className="space-y-2">
          <div>
            <label className="block text-[10px] font-medium text-slate-700 mb-0.5">소속 지사</label>
            <select className="w-full px-2 py-1 text-xs bg-white border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-blue-500 focus:border-transparent transition-all">
              <option value="">선택하세요</option>
            </select>
          </div>

          <InputField
            label="변전소 ID"
            placeholder="예: SS-AA-01"
            defaultValue="예: SS-AA-01"
          />

          <InputField
            label="변전소 이름"
            placeholder="예: AA변전소"
            defaultValue="예: AA변전소"
          />

          <InputField
            label="에이전트 ID"
            placeholder="예: HQ-D-AA-SCADA-01"
            defaultValue="예: HQ-D-AA-SCADA-01"
          />

          <InputField
            label="에이전트 이름"
            placeholder="예: SCADA 서버"
            defaultValue="예: SCADA 서버"
          />
        </div>
      </section>

      {/* Server Connection Section */}
      <section className="bg-gradient-to-br from-green-50 to-emerald-50 rounded-lg p-3 border border-green-100">
        <div className="flex items-center gap-1.5 mb-2">
          <div className="p-1 bg-green-100 rounded">
            <Server className="w-3 h-3 text-green-600" />
          </div>
          <h2 className="text-xs font-semibold text-slate-800">서버 연결</h2>
        </div>

        <div className="space-y-2">
          <InputField
            label="서버 URL"
            placeholder="https://192.168.1.100:30100"
            defaultValue="https://192.168.1.100:30100"
            icon={<Globe className="w-3 h-3 text-slate-400" />}
          />

          <InputField
            label="API Key"
            placeholder="API 키를 입력하세요"
            type="password"
            icon={<Key className="w-3 h-3 text-slate-400" />}
          />

          <InputField
            label="인증서 지문"
            placeholder="(선택) 서버 인증서 Thumbprint"
            defaultValue="(선택) 서버 인증서 Thumbprint"
          />

          <div className="flex items-end gap-2">
            <div className="flex-1">
              <label className="block text-[10px] font-medium text-slate-700 mb-0.5">
                Heartbeat 간격
              </label>
              <input
                type="number"
                defaultValue="30"
                className="w-full px-2 py-1 text-xs bg-white border border-slate-200 rounded focus:outline-none focus:ring-1 focus:ring-green-500 focus:border-transparent transition-all"
              />
            </div>
            <span className="text-xs text-slate-600 pb-1">초</span>
          </div>
        </div>
      </section>
    </div>
  );
}