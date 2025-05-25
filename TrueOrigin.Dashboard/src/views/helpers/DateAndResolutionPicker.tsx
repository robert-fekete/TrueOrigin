import { useEffect, useMemo, useState } from "react";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { DateTimePicker } from "@/components/ui/custom/date-time-picker";
import { DatePresetButton } from "@/components/ui/custom/date-preset-button";
import { AllResolutions, Resolution } from "@/models/metrics/Resolution";

export interface DateAndResolutionPickerProps {
  from: Date;
  setFrom: (from: Date) => void;
  to: Date;
  setTo: (to: Date) => void;
  resolution: Resolution;
  setResolution: (resolution: Resolution) => void;
  defaultPreset?: string;
}

export default function DateAndResolutionPicker({
  from,
  setFrom,
  to,
  setTo,
  resolution,
  setResolution,
  defaultPreset,
}: DateAndResolutionPickerProps) {
  const [selectedPreset, setSelectedPreset] = useState<string | undefined>(
    defaultPreset
  );

  const component = (
    <div className="flex gap-4 items-end">
      <div className="flex flex-col gap-1">
        <DatePresetButton
          setFrom={setFrom}
          setTo={setTo}
          setResolution={setResolution}
          setPreset={setSelectedPreset}
          preset={selectedPreset}
        />
      </div>

      <div className="flex flex-col gap-1">
        <label className="text-sm font-medium">From</label>
        <DateTimePicker
          hourCycle={24}
          yearRange={3}
          weekStartsOn={1}
          displayFormat={{ hour24: "yyyy/MM/dd HH:mm" }}
          granularity="minute"
          value={from}
          onChange={(date) => {
            if (date) {
              setFrom(date);
              setSelectedPreset(undefined);
            }
          }}
        />
      </div>

      <div className="flex flex-col gap-1">
        <label className="text-sm font-medium">To</label>
        <DateTimePicker
          hourCycle={24}
          yearRange={3}
          weekStartsOn={1}
          displayFormat={{ hour24: "yyyy/MM/dd HH:mm" }}
          granularity="minute"
          value={to}
          onChange={(date) => {
            if (date) {
              setTo(date);
              setSelectedPreset(undefined);
            }
          }}
        />
      </div>

      <div>
        <label className="block text-sm font-medium">Resolution</label>
        <Select
          value={resolution}
          onValueChange={(res) => {
            setResolution(res as Resolution);
            setSelectedPreset(undefined);
          }}
        >
          <SelectTrigger className="w-[100px]">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            {AllResolutions.map((res) => (
              <SelectItem value={res} key={res}>
                {res}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>
    </div>
  );

  return component;
}
