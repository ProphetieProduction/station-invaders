"""Local Glue Lab tracker. Only normalized controls go to the parent process.

To recreate the Windows environment from the Station-Invaders directory:
    uv venv --python 3.12 .glue-camera
    uv pip install --python .glue-camera/Scripts/python.exe mediapipe==0.10.21 numpy==1.26.4 opencv-contrib-python==4.11.0.86
"""
import json
import math
import sys
import threading

import cv2
import mediapipe as mp
import numpy as np


def controls(image, hands, faces):
    rgb = cv2.cvtColor(cv2.flip(image, 1), cv2.COLOR_BGR2RGB)
    result = hands.process(rgb)
    frame = {}
    for landmarks, side in zip(result.multi_hand_landmarks or [], result.multi_handedness or []):
        points = landmarks.landmark
        def distance(a, b):
            return math.hypot((points[a].x - points[b].x) * image.shape[1],
                              (points[a].y - points[b].y) * image.shape[0])

        palm = max(1, distance(5, 17))
        frame[side.classification[0].label.lower()] = {
            "seen": True, "x": points[9].x, "y": 1 - points[9].y,
            "pinch": distance(4, 8) / palm,
        }
    detections = faces.process(rgb).detections
    if detections:
        box = detections[0].location_data.relative_bounding_box
        frame["head"] = {"seen": True, "x": box.xmin + box.width / 2,
                         "y": 1 - box.ymin - box.height / 2, "size": box.width}
    return frame


def main():
    with mp.solutions.hands.Hands(max_num_hands=2, model_complexity=0) as hands, \
            mp.solutions.face_detection.FaceDetection() as faces:
        if "--check" in sys.argv:
            print(controls(np.zeros((480, 640, 3), np.uint8), hands, faces))
            return
        stop = threading.Event()

        def monitor_parent():
            sys.stdin.readline()
            stop.set()

        threading.Thread(target=monitor_parent, daemon=True).start()
        camera = cv2.VideoCapture(0, cv2.CAP_DSHOW)
        try:
            if not camera.isOpened():
                return
            camera.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
            camera.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
            while not stop.is_set():
                ok, image = camera.read()
                if not ok:
                    break
                print(json.dumps(controls(image, hands, faces)), flush=True)
        finally:
            camera.release()


if __name__ == "__main__":
    main()
