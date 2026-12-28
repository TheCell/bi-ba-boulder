import * as THREE from 'three';
import { fitCameraToCenteredObject } from './camera-utils';

describe('fitCameraToCenteredObject', (): void => {
  it('keeps the camera distance and far plane consistent when the model is translated', (): void => {
    const centeredModel = new THREE.Mesh(new THREE.BoxGeometry(20, 20, 2));
    const translatedModel = new THREE.Mesh(new THREE.BoxGeometry(20, 20, 2));
    translatedModel.position.z = 10;

    const centeredCamera = new THREE.PerspectiveCamera(75, 1.5, 0.001, 1000);
    const translatedCamera = new THREE.PerspectiveCamera(75, 1.5, 0.001, 1000);

    fitCameraToCenteredObject(centeredCamera, centeredModel);
    fitCameraToCenteredObject(translatedCamera, translatedModel);

    const centered = new THREE.Box3().setFromObject(centeredModel).getCenter(new THREE.Vector3());
    const translated = new THREE.Box3().setFromObject(translatedModel).getCenter(new THREE.Vector3());

    expect(centeredCamera.position.distanceTo(centered)).toBeCloseTo(
      translatedCamera.position.distanceTo(translated),
      6
    );
    expect(centeredCamera.far).toBeCloseTo(translatedCamera.far, 6);
  });
});
